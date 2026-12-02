# Pruebas dientes del acceso: semilla, cardan, paleta y carenado

Item 454. La tanda de los items 440 y 448 dejó cuatro suites del núcleo sin fila
de auditoría en `tools/cobertura-mutacion.ps1`: `TerrainSeedTests` (16 casos),
`GimbalToggleTests` (5), `PartColorPaletteTests` (4) y `FairingIdentityTests`
(3). Con este informe entran al índice y la cifra de suites con auditoría pasa de
**114 a 118 de 118**. La suite de la semilla suma una aserción (`0000000`) para
el tope de seis dígitos, que ninguna prueba fijaba: la suite completa pasa de
**951 a 952** casos.

Método por fila: (1) una edición de una o dos líneas en `src/`; (2) `dotnet build
tests/Ors.Core.Tests/Ors.Core.Tests.csproj -t:Rebuild` y `dotnet test --no-build
--filter "FullyQualifiedName~<suite>"` (el `-t:Rebuild` es obligatorio:
`Copy-Item` devuelve la fecha vieja al archivo restaurado y MSBuild saltea la
compilación); (3) restauración por copia byte a byte y comparación de SHA-256
contra el archivo leído antes de mutar. **34 mutaciones distintas, 35
aplicaciones y 35 restauraciones con SHA-256 idéntico.**

Citas re-ancladas el 30/11/2026 (item 471) al código vivo: el número de línea y
el rango de método de cada fila apuntan al archivo de hoy, y el texto citado es
el de hoy. La mutación aplicada, la corrida observada y el veredicto no cambian:
solo se corrige la cita. Donde el código cambió de forma, la fila cita la línea
que hoy cumple la misma función.

## Inventario de ramas

`metodo` es el rango del método en el archivo de prueba final; `rama` es el
código del núcleo que ese método mira.

| grupo | metodo | lineas (archivo:linea) | rama vigilada |
|---|---|---|---|
| TerrainSeedTests | `SemillaEscrita_SeLeeComoElNumeroQueEscribioElJugador` | `TerrainSeedTests.cs:27-31` | `TerrainSeeds.cs:60-86` recorte, dígitos, acumulación y valor |
| TerrainSeedTests | `SemillaInvalida_SeRechazaSinInventarUnValor` | `TerrainSeedTests.cs:43-47` | `TerrainSeeds.cs:53-76` rechazo y `seed` en cero |
| TerrainSeedTests | `SinTexto_NoHaySemilla` | `TerrainSeedTests.cs:50-54` | `TerrainSeeds.cs:55-58` el nulo |
| TerrainSeedTests | `ElRangoSeRecortaYSeEscribeEnElFormatoDeLaPantalla` | `TerrainSeedTests.cs:142-149` | `TerrainSeeds.cs:96` clamp y `:100` formato |
| TerrainSeedTests | `LaSemillaElegida_CambiaElRelieveYLaDeFabricaEsElTerrenoDeSiempre` | `TerrainSeedTests.cs:152-177` | `DefaultSolarSystem.cs:64` y `SolarSystem.cs:177` cableado |
| GimbalToggleTests | `SinMotorConCardan_NoCambiaNadaNiCuentaNinguno` | `GimbalToggleTests.cs:19-30` | `GimbalRules.cs:56` y `:73-76` |
| GimbalToggleTests | `PrimerToque_ApagaTodosLosMotoresConCardanYElSegundoLosEnciende` | `GimbalToggleTests.cs:33-51` | `GimbalRules.cs:78-92` sentido y escritura |
| GimbalToggleTests | `UnMotorDesprendido_NoCuentaNiCambia` | `GimbalToggleTests.cs:54-66` | `GimbalRules.cs:56` el filtro `Attached` |
| GimbalToggleTests | `UnEstadoMezclado_ConvergeAlEncendidoEnUnSoloToque` | `GimbalToggleTests.cs:69-78` | `GimbalRules.cs:78-92` convergencia |
| GimbalToggleTests | `ConElCardanApagado_ElMotorNoVectorizaNiInclinaElEmpuje` | `GimbalToggleTests.cs:134-164` | `Vessel.cs:615-626` la física |
| PartColorPaletteTests | `SinColorPropio_ElPrimerToquePintaElPrimerColor` | `PartColorPaletteTests.cs:18-21` | `PartColorPalette.cs:45-48` |
| PartColorPaletteTests | `ElCicloRecorreLaPaletaEnteraYVuelveAlCatalogo` | `PartColorPaletteTests.cs:24-35` | `PartColorPalette.cs:50-66` |
| PartColorPaletteTests | `UnColorQueNoEstaEnLaPaleta_VuelveAlPrimero` | `PartColorPaletteTests.cs:38-43` | `PartColorPalette.cs:61-64` |
| PartColorPaletteTests | `LaPaleta_TieneColoresDistintosYNoVacios` | `PartColorPaletteTests.cs:46-61` | `PartColorPalette.cs:26-34` la lista |
| FairingIdentityTests | `ElCarenadoDelCatalogo_SeReconoceYOfreceSepararlo` | `FairingIdentityTests.cs:46-57` | `PartDefinition.cs:39` y `:159-160` |
| FairingIdentityTests | `UnCarenadoFueraDeAerodinamica_NoSeReconoceNiOfreceSepararlo` | `FairingIdentityTests.cs:60-71` | `PartDefinition.cs:159-160` y `ActivationZone.cs:241` |
| FairingIdentityTests | `EnElCatalogo_ElPrefijoYLaCategoriaDanElMismoVeredicto` | `FairingIdentityTests.cs:74-92` | `PartDefinition.cs:159-160` y `PartCatalog.cs:470` |

## Tabla

`rama` es la rama del núcleo que la prueba mira; `corrida` cita la línea de la
aserción que falló, con el archivo de prueba final.

| # | suite | prueba | rama | mutación | corrida | rojo observado | veredicto |
|---|---|---|---|---|---|---|---|
| 1 | TerrainSeedTests | `SemillaEscrita_SeLeeComoElNumeroQueEscribioElJugador` | `TerrainSeeds.cs:60` el recorte del texto | `:60` `text.AsSpan.Trim` → `text.AsSpan` | FALLO en `TerrainSeedTests.cs:29` | `SemillaEscrita...(texto: " 7 ", esperada: 7)` / `Assert.True Failure` / `Expected: True` / `Actual:   False` / `Con error: 1, Superado: 15` | muerde |
| 2 | TerrainSeedTests | `SemillaEscrita_SeLeeComoElNumeroQueEscribioElJugador` | `TerrainSeeds.cs:62` el tope de seis dígitos | `:62` `span.Length > DigitsOf(maximum)` → `span.Length > 5` | FALLO en `TerrainSeedTests.cs:29` | `(texto: "000042", esperada: 42)` y `(texto: "999999", esperada: 999999)` / `Assert.True Failure` / `Con error: 2, Superado: 14` | muerde |
| 3 | TerrainSeedTests | `SemillaInvalida_SeRechazaSinInventarUnValor` | `TerrainSeeds.cs:73-76` solo dígitos | `:73-76` se elimina el `return false` del carácter no numérico | FALLO en `TerrainSeedTests.cs:45` | `(texto: "-5")`, `(texto: "12a")`, `(texto: "4 2")`, `(texto: "1,5")` / `Assert.False Failure` / `Expected: False` / `Actual:   True` / `Con error: 4, Superado: 12` | muerde |
| 4 | TerrainSeedTests | `SemillaEscrita_SeLeeComoElNumeroQueEscribioElJugador` | `TerrainSeeds.cs:81` el borde superior `Maximum` | `:81` `value > maximum` → `value >= maximum` | FALLO en `TerrainSeedTests.cs:29` | `(texto: "999999", esperada: 999999)` / `Assert.True Failure` / `Expected: True` / `Actual:   False` / `Con error: 1, Superado: 15` | muerde |
| 5 | TerrainSeedTests | `SemillaEscrita_SeLeeComoElNumeroQueEscribioElJugador` | `TerrainSeeds.cs:78` la acumulación decimal | `:78` `value * 10 +` → `value +` | FALLO en `TerrainSeedTests.cs:30` | `(texto: "4242", esperada: 4242)` / `Expected: 4242` / `Actual:   12`; `999999` → 54; `000042` → 6 / `Con error: 3, Superado: 13` | muerde |
| 6 | TerrainSeedTests | `SemillaInvalida_SeRechazaSinInventarUnValor` | `TerrainSeeds.cs:53` la semilla arranca en cero | `:53` `seed = 0` → `seed = -1` | FALLO en `TerrainSeedTests.cs:46` y `:53` | `Assert.Equal Failure: Values differ` / `Expected: 0` / `Actual:   -1` en los 9 casos inválidos y en `SinTexto_NoHaySemilla` / `Con error: 10, Superado: 7` | muerde |
| 7 | TerrainSeedTests | `SinTexto_NoHaySemilla` | `TerrainSeeds.cs:55-58` el nulo se rechaza | `:57` `return false` → `return true` | FALLO en `TerrainSeedTests.cs:52` | `Assert.False Failure` / `Expected: False` / `Actual:   True` / `Con error: 1, Superado: 15` | muerde |
| 8 | TerrainSeedTests | `ElRangoSeRecortaYSeEscribeEnElFormatoDeLaPantalla` | `TerrainSeeds.cs:96` el clamp del rango | `:96` `System.Math.Clamp(seed, 0, Maximum)` → `seed` | FALLO en `TerrainSeedTests.cs:144` | `Expected: 999999` / `Actual:   1000000` / `Con error: 1, Superado: 15` | muerde |
| 9 | TerrainSeedTests | `ElRangoSeRecortaYSeEscribeEnElFormatoDeLaPantalla` | `TerrainSeeds.cs:96` el borde inferior del clamp | `:96` `Clamp(seed, 0, Maximum)` → `Clamp(seed, -1, Maximum)` | FALLO en `TerrainSeedTests.cs:145` | `Expected: 0` / `Actual:   -1` / `Con error: 1, Superado: 15` | muerde |
| 10 | TerrainSeedTests | `ElRangoSeRecortaYSeEscribeEnElFormatoDeLaPantalla` | `TerrainSeeds.cs:100` el formato normaliza | `:100` `Normalize(seed).ToString(...)` → `seed.ToString(...)` | FALLO en `TerrainSeedTests.cs:148` | `Assert.Equal Failure: Strings differ` / `Expected: "0"` / `Actual:   "-3"` / `Con error: 1, Superado: 15` | muerde |
| 11 | TerrainSeedTests | `LaSemillaElegida_CambiaElRelieveYLaDeFabricaEsElTerrenoDeSiempre` | `DefaultSolarSystem.cs:64` el cableado de ajustes al mundo | `:64` `settings.TerrainSeed` → `0` | FALLO en `TerrainSeedTests.cs:159` | `Expected: 4242` / `Actual:   0` / `Con error: 1, Superado: 15` | muerde |
| 12 | TerrainSeedTests | `LaSemillaElegida_CambiaElRelieveYLaDeFabricaEsElTerrenoDeSiempre` | `SolarSystem.cs:177` el cableado de ajustes al generador | `:177` `seed: Settings.TerrainSeed` → `seed: 0` | FALLO en `TerrainSeedTests.cs:176` | `solo 0 de 360 alturas cambiaron` / `Con error: 1, Superado: 15` | muerde |
| 13 | TerrainSeedTests | `SemillaInvalida_SeRechazaSinInventarUnValor` | `TerrainSeeds.cs:62` el tope de longitud sin el de valor | `:62` se elimina `\|\| span.Length > DigitsOf(maximum)` y solo queda la comprobación de vacío | primera corrida VERDE (`Superado: 16`); con `InlineData("0000000")`: FALLO en `TerrainSeedTests.cs:45` | `(texto: "0000000")` / `Assert.False Failure` / `Expected: False` / `Actual:   True` / `Con error: 1, Superado: 16` | muerde |
| 14 | TerrainSeedTests | `SemillaEscrita_SeLeeComoElNumeroQueEscribioElJugador` | `TerrainSeeds.cs:86` el valor leído se devuelve | `:86` `seed = (int)value` → `seed = 0` | FALLO en `TerrainSeedTests.cs:30` | `(texto: "4242", esperada: 4242)` / `Expected: 4242` / `Actual:   0` / `Con error: 4, Superado: 12` | muerde |
| 15 | GimbalToggleTests | `SinMotorConCardan_NoCambiaNadaNiCuentaNinguno` | `GimbalRules.cs:75` el resultado sin motores | `:75` `new GimbalToggle(false, 0)` → `new GimbalToggle(true, 0)` | FALLO en `GimbalToggleTests.cs:28` | `Assert.False Failure` / `Expected: False` / `Actual:   True` / `Con error: 1, Superado: 4` | muerde |
| 16 | GimbalToggleTests | `UnMotorDesprendido_NoCuentaNiCambia` | `GimbalRules.cs:56` el filtro `Attached` | `:56` se quita `part.Attached &&` | FALLO en `GimbalToggleTests.cs:62` | `Expected: 1` / `Actual:   2` / `Con error: 1, Superado: 4` | muerde |
| 17 | GimbalToggleTests | `SinMotorConCardan_NoCambiaNadaNiCuentaNinguno` | `GimbalRules.cs:56` el filtro `HasGimbal` | `:56` `part.Definition.HasGimbal` → `true` | FALLO en `GimbalToggleTests.cs:27` y `:38` | `Expected: 0` / `Actual:   2`; `PrimerToque...` `Expected: 2` / `Actual:   7`; `UnMotorDesprendido...` `Expected: 1` / `Actual:   6` / `Con error: 3, Superado: 2` | muerde |
| 18 | GimbalToggleTests | `UnEstadoMezclado_ConvergeAlEncendidoEnUnSoloToque` | `GimbalRules.cs:89-92` la escritura del estado | `:91` `part.GimbalOn = turnOn` → `part.GimbalOn = !turnOn` | FALLO en `GimbalToggleTests.cs:77` | `Assert.All Failure: 2 out of 2 items in the collection did not pass.` / `Assert.True Failure` / `Expected: True` / `Actual:   False` / `Con error: 4, Superado: 1` | muerde |
| 19 | GimbalToggleTests | `PrimerToque_ApagaTodosLosMotoresConCardanYElSegundoLosEnciende` | `GimbalRules.cs:78-87` el sentido sale del estado actual | `:82` `if (!part.GimbalOn)` → `if (part.GimbalOn)` | FALLO en `GimbalToggleTests.cs:43` | `Assert.False Failure` / `Expected: False` / `Actual:   True`; también `:161` y `:63` / `Con error: 3, Superado: 2` | muerde |
| 20 | GimbalToggleTests | `ConElCardanApagado_ElMotorNoVectorizaNiInclinaElEmpuje` | `Vessel.cs:615` la física consulta `GimbalOn` | `:615` se quita `&& part.GimbalOn` | FALLO en `GimbalToggleTests.cs:161` | `Assert.Equal Failure: Values are not within 9 decimal places` / `Expected: 0 (rounded from 0)` / `Actual:   -82,033613122999995 (rounded from -82,033613123091385)` / `Con error: 1, Superado: 4` | muerde |
| 21 | PartColorPaletteTests | `SinColorPropio_ElPrimerToquePintaElPrimerColor` | `PartColorPalette.cs:45-48` el nulo empieza el ciclo | `:47` `Colors[0]` → `Colors[Colors.Count - 1]` | FALLO en `PartColorPaletteTests.cs:20` | `Expected: PartColor { R = 58, G = 110, B = 190 }` / `Actual:   PartColor { R = 60, G = 60, B = 70 }`; también `ElCiclo...:31` / `Con error: 2, Superado: 2` | muerde |
| 22 | PartColorPaletteTests | `ElCicloRecorreLaPaletaEnteraYVuelveAlCatalogo` | `PartColorPalette.cs:50-59` la búsqueda del color actual | `:54` `Colors[i] == color` → `Colors[i] != color` | FALLO en `PartColorPaletteTests.cs:31` | `Expected: PartColor { R = 192, G = 80, B = 77 }` / `Actual:   PartColor { R = 79, G = 138, B = 79 }`; también `:42` / `Con error: 2, Superado: 2` | muerde |
| 23 | PartColorPaletteTests | `ElCicloRecorreLaPaletaEnteraYVuelveAlCatalogo` | `PartColorPalette.cs:66` el último escalón vuelve al catálogo | `:66` `: null` → `: Colors[0]` | FALLO en `PartColorPaletteTests.cs:34` | `Assert.Null Failure: Value of type 'Nullable<PartColor>' has a value` / `Expected: null` / `Actual:   PartColor { R = 58, G = 110, B = 190 }` / `Con error: 1, Superado: 3` | muerde |
| 24 | PartColorPaletteTests | `UnColorQueNoEstaEnLaPaleta_VuelveAlPrimero` | `PartColorPalette.cs:61-64` un color ajeno vuelve al primero | `:63` `return Colors[0];` → `return null;` | FALLO en `PartColorPaletteTests.cs:42` | `Expected: PartColor { R = 58, G = 110, B = 190 }` / `Actual:   null` / `Con error: 1, Superado: 3` | muerde |
| 25 | PartColorPaletteTests | `LaPaleta_TieneColoresDistintosYNoVacios` | `PartColorPalette.cs:26-34` la lista de colores | `:29` el segundo color se reemplaza por una copia del primero | FALLO en `PartColorPaletteTests.cs:58` | `Assert.NotEqual Failure: Values are equal` / `Expected: Not PartColor { R = 58, G = 110, B = 190 }` / `Actual:       PartColor { R = 58, G = 110, B = 190 }`; también `ElCiclo...:31` / `Con error: 2, Superado: 2` | muerde |
| 26 | FairingIdentityTests | `ElCarenadoDelCatalogo_SeReconoceYOfreceSepararlo` | `PartDefinition.cs:39` el prefijo del carenado | `:39` `"fairing"` → `"faring"` | FALLO en `FairingIdentityTests.cs:53` | `Assert.True Failure` / `Expected: True` / `Actual:   False`; también `EnElCatalogo...:87` / `Con error: 2, Superado: 1` | muerde |
| 27 | FairingIdentityTests | `UnCarenadoFueraDeAerodinamica_NoSeReconoceNiOfreceSepararlo` | `PartDefinition.cs:159-160` la categoría aerodinámica | `:159-160` se quita `Category == PartCategory.Aerodynamic &&` | FALLO en `FairingIdentityTests.cs:67` | `Assert.False Failure` / `Expected: False` / `Actual:   True` / `Con error: 1, Superado: 2` | muerde |
| 28 | FairingIdentityTests | `UnCarenadoFueraDeAerodinamica_NoSeReconoceNiOfreceSepararlo` | `ActivationZone.cs:241` la zona lee el predicado común | `:241` `part.Definition.IsFairing` → `part.Definition.Id.StartsWith("fairing", OrdinalIgnoreCase)` | FALLO en `FairingIdentityTests.cs:68` | `Assert.DoesNotContain Failure: Filter matched in collection` / `Con error: 1, Superado: 2` | muerde |
| 29 | FairingIdentityTests | `EnElCatalogo_ElPrefijoYLaCategoriaDanElMismoVeredicto` | `PartDefinition.cs:159-160` el prefijo como única fórmula | `:159-160` `IsFairing` → `Category == PartCategory.Aerodynamic` | FALLO en `FairingIdentityTests.cs:87` | `Assert.All Failure: 2 out of 30 items in the collection did not pass.` / `Assert.Equal Failure: Values differ` / `Expected: False` / `Actual:   True` / `Con error: 1, Superado: 2` | muerde |
| 30 | FairingIdentityTests | `EnElCatalogo_ElPrefijoYLaCategoriaDanElMismoVeredicto` | `PartCatalog.cs:470` la categoría de la pieza de fábrica | `:470` `PartCategory.Aerodynamic` → `PartCategory.Structural` | FALLO en `FairingIdentityTests.cs:86` | `Assert.All Failure: 1 out of 1 items in the collection did not pass.` / `Expected: Aerodynamic` / `Actual:   Structural`; también `ElCarenado...:53` / `Con error: 2, Superado: 1` | muerde |

## El hueco que se cerró con una aserción

| # | rama | aserción agregada | por qué no caía |
|---|---|---|---|
| 13 | `TerrainSeeds.cs:62` el tope de seis dígitos | `TerrainSeedTests.cs:41` `[InlineData("0000000")]` en `SemillaInvalida_SeRechazaSinInventarUnValor` | las entradas de más de seis dígitos que ya probaba la suite (`1000000`, `1234567`) también superan `Maximum`, así que las rechazaba la comprobación de valor. Sin el tope de longitud la suite quedaba en `Superado: 16`; el texto de siete ceros entraba como semilla 0 |

## Equivalentes por dominio

Cuatro mutaciones dejan la suite en verde y no son huecos:

| # | rama | mutación | por qué es equivalente |
|---|---|---|---|
| E1 | `TerrainSeeds.cs:81-84` la comprobación `value > maximum` | se elimina el bloque completo | con `span.Length <= DigitsOf(maximum)` el valor máximo posible es 999999 = `Maximum`, así que la rama es inalcanzable. El borde observable se fijó cambiando `>` por `>=` (fila 4) |
| E2 | `TerrainSeeds.cs:55-58` el nulo | se elimina el bloque `if (text is null)` | `AsSpan` sobre un `string` nulo devuelve un span vacío y la comprobación de longitud lo rechaza igual: `SinTexto_NoHaySemilla` sigue verde. Es defensa redundante, no una regla sin cubrir |
| E3 | `GimbalRules.cs:73-76` la salida temprana | se elimina el `if (motors.Count == 0)` | con cero motores los dos recorridos no hacen nada y el `return` final devuelve `new GimbalToggle(false, 0)`, el mismo valor. La prueba fija el valor (fila 15), no la bifurcación |
| E4 | `TerrainGenerator.cs:55` el corrimiento `_seed * 0.001` | se quita el término de la entrada del ruido | la semilla también entra por `HashToUnit` (`TerrainGenerator.cs:111`), así que dos semillas siguen dando relieve distinto; el corrimiento solo desplaza qué muestra se lee. La afirmación de la prueba (semilla distinta, relieve distinto) se mantiene |

## Lo que estas pruebas no cubren

- **El cableado de la escena.** `TerrainSeeds.TryParse` tiene un solo llamador
  fuera de las pruebas: `game/Scripts/DifficultySelector.cs:227`. El aviso con
  `TerrainSeeds.Maximum` (`:229`), `Format` (`:187`, `:204`) y el rango del botón
  aleatorio (`:243`) viven en `game/`, que esta unidad no toca: ninguna mutación
  de esas líneas se puede observar desde el runner del núcleo.
- **El segundo lector del carenado.** `game/Scripts/Hud.Telemetry.cs:520` lee
  `IsFairing`; el núcleo fija el predicado (filas 26-30), no la línea del HUD.
- **La persistencia.** `TerrainSeed` viaja en `SaveGame.cs:590` y `:776`, y
  `GimbalOn` en `:617`/`:976`. El item 440 no nombra el formato guardado y esas
  líneas no se mutaron.
- **El toque de tecla.** `game/Scripts/Main.cs:2878` y `Editor.cs:2294` llaman a
  `GimbalRules.Toggle` y `PartColorPalette.Next`; la regla del núcleo está
  cubierta, el enlace de tecla no.

## Evidencia literal

Línea base antes de tocar nada:

`text
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj
  Correctas! - Con error:     0, Superado:   951, Omitido:     0, Total:   951, Duración: 4 s
pwsh tools/cobertura-mutacion.ps1
   suites con auditoria: 114 / 118
   suites sin auditoria: 4
   pruebas auditadas: 318 de 951 (33,4 %)
   filas de hueco: 41  ->  abiertas 0 | cerradas despues 41
`

Cierre, sin mutaciones y tras `-t:Rebuild`:

`text
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --no-build
  Correctas! - Con error:     0, Superado:   952, Omitido:     0, Total:   952, Duración: 2 s
pwsh tools/cobertura-mutacion.ps1
  == Informes leidos: 55
     tablas de auditoria: 59
     suites con auditoria: 118 / 118
     suites sin auditoria: 0
     pruebas auditadas: 335 de 952 (35,2 %)
     veredictos (filas): muerde 480 | diente corto 8 | no muerde 23 | sin clasificar 10
     filas de hueco: 41  ->  abiertas 0 | cerradas despues 41
  == Huecos abiertos (0)
     335 auditadas + 617 en suites auditadas sin auditar + 0 en suites sin auditar = 952   [OK]
  == Suites sin auditoria (0), orden alfabetico
`

Las tres tablas de este informe que no son de auditoría (inventario, aserción
agregada y equivalentes) quedan en `tablas ignoradas`; no aportan filas no
resueltas.

## `src/` idéntico

`text
src, 101 archivos.cs, SHA-256 agregado antes de la primera mutación: AA725307B848D9529181BD9D959BB887832484568F5D98D0D918F60F2C2D1081
src, 101 archivos.cs, SHA-256 agregado al cerrar:                    AA725307B848D9529181BD9D959BB887832484568F5D98D0D918F60F2C2D1081
Ors.Core.dll antes de la primera mutación:                            46F0433A8FD68B112FC20D7170C8BDCB9835906B7B7622F3F2229D23D74204D9
Ors.Core.dll tras -t:Rebuild (y con la suite en 952):                 46F0433A8FD68B112FC20D7170C8BDCB9835906B7B7622F3F2229D23D74204D9
`

El agregado es el SHA-256 de la concatenación, en orden de ruta, de los SHA-256
en hexadecimal de cada `.cs` de `src/` (sin `bin/` ni `obj/`). Las 35
restauraciones compararon además el SHA-256 del archivo restaurado contra el
contenido leído antes de mutar: 35 idénticas.

## Key Learnings

- Un tope de longitud se audita con una entrada que no roce el rango de valor:
  siete ceros, no un millón. Las entradas de siete dígitos no nulos las rechaza
  el `Maximum` aunque el tope de longitud desaparezca.
- El cableado se audita en dos saltos: `DefaultSolarSystem.cs:64` lleva el ajuste
  al mundo y `SolarSystem.cs:177` al generador. El primero rompe la semilla
  guardada; el segundo, el relieve.
- Sacar un `if` que devuelve el mismo valor que el camino general (nulo de
  `TryParse`, salida temprana de `Toggle`) deja verde: eso es equivalencia, no
  hueco, y se documenta en prosa y no como fila.
