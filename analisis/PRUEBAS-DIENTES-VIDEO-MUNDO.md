# Pruebas dientes de video y mundo

Item 412. `VideoSettingsTests` (8 pruebas, item 410) y `WorldSettingsTests` (7,
item 411) eran las dos suites sin fila de auditoria en
`tools/cobertura-mutacion.ps1` (109 de 111). Pasan a **10 y 10 pruebas**: las
cinco nuevas cierran las cinco ramas que ninguna prueba miraba. Con este informe
las dos suites entran al indice: **111 de 111** y los huecos abiertos siguen en
**0**.

Metodo por fila: (1) una edicion en `src/`; (2)
`dotnet build tests/Ors.Core.Tests/Ors.Core.Tests.csproj -t:Rebuild` y
`dotnet test --no-build --filter "FullyQualifiedName~<suite>"` (el `-t:Rebuild`
es obligatorio: la restauracion por copia devuelve la fecha vieja al archivo y
MSBuild saltea la compilacion); (3) restauracion byte a byte y comparacion de
SHA-256 contra el contenido leido antes de mutar. **37 mutaciones distintas, 46
aplicaciones y 46 restauraciones con SHA-256 identico.** Una aplicacion no entra
en la tabla: la semilla atada a `Environment.TickCount` cambiaba las anclas pero
no separaba dos sistemas construidos en el mismo tick, asi que la fila 21 usa el
reloj de alta resolucion. Las filas se volvieron a
correr contra el archivo de prueba final, asi que todas las lineas citadas son
las del arbol que queda.

## Tabla

`rama` es la rama del nucleo que la prueba mira; `corrida` cita la linea de la
aserción que falló, con el archivo de prueba final.

| # | suite | prueba | rama | mutación | corrida | rojo observado | veredicto |
|---|---|---|---|---|---|---|---|
| 1 | VideoSettingsTests | `LaResolucionBase_EsLaDelViewport` | `VideoModes.cs:40` `IsSupported` consulta la tabla | `:40` `=> Supported.Contains(resolution);` → `=> false;` | FALLO en `VideoSettingsTests.cs:45` (y `:53`, `:79`) | `Assert.True Failure` / `Expected: True` / `Actual: False` | muerde |
| 2 | VideoSettingsTests | `LaResolucionBase_EsLaDelViewport` | `VideoModes.cs:37` la base es la primera de la lista | `:37` `=> Supported[0];` → `=> Supported[1];` | FALLO en `VideoSettingsTests.cs:44` | `Expected: 1280x720` / `Actual: 1600x900` | muerde |
| 3 | VideoSettingsTests | `LaListaSoportada_EsLaEscrita` | `VideoModes.cs:31` la lista ofrece 1920x1080 | `:31` `new VideoResolution(1920, 1080),` → `new VideoResolution(1920, 1200),` | FALLO en `VideoSettingsTests.cs:32` (y `:36`) | `Expected: "1920x1080"` / `Actual: "1920x1200"` | muerde |
| 4 | VideoSettingsTests | `LaListaSoportada_EsLaEscrita` | `VideoModes.cs:12` el texto es ancho x alto | `:12` `$"{Width}x{Height}"` → `$"{Height}x{Width}"` | FALLO en `VideoSettingsTests.cs:32` (y `:34`) | `Expected: "1280x720"` / `Actual: "720x1280"` | muerde |
| 5 | VideoSettingsTests | `UnaResolucionSoportada_SeConserva` | `GameSettings.cs:75` una resolucion de la lista se conserva | `:75` `? Resolution` → `? VideoModes.Default` | FALLO en `VideoSettingsTests.cs:53` | `Expected: 1920x1080` / `Actual: 1280x720` | muerde |
| 6 | VideoSettingsTests | `UnaResolucionFueraDeLaLista_SeRecortaALaBase` | `GameSettings.cs:76` fuera de la lista cae en la base | `:76` `: VideoModes.Default,` → `: Resolution,` | FALLO en `VideoSettingsTests.cs:64` | `Expected: 1280x720` / `Actual: 4000x3000` | muerde |
| 7 | VideoSettingsTests | `UnaResolucionFueraDeLaLista_SeRecortaALaBase` | `VideoModes.cs:40` `IsSupported` rechaza lo que no esta en la lista | `:40` `=> Supported.Contains(resolution);` → `=> true;` | FALLO en `VideoSettingsTests.cs:64` | `Expected: 1280x720` / `Actual: 4000x3000` | muerde |
| 8 | VideoSettingsTests | `GuardarYCargar_ConservaPantallaYResolucion` | `GameSettings.cs:69` el recorte conserva pantalla completa | `:69` `Fullscreen = Fullscreen,` → `Fullscreen = false,` | FALLO en `VideoSettingsTests.cs:78` | `Assert.True Failure` / `Expected: True` / `Actual: False` | muerde |
| 9 | VideoSettingsTests | `GuardarYCargar_ConservaPantallaYResolucion` | `GameSettingsStore.cs:45` la lectura devuelve lo leido recortado | `:45` `return settings?.Clamped ?? GameSettings.Default;` → `return GameSettings.Default;` | FALLO en `VideoSettingsTests.cs:78` | `Assert.True Failure` / `Expected: True` / `Actual: False` | muerde |
| 10 | VideoSettingsTests | `UnArchivoSinCamposDeVideo_ConservaLoDemas` | `GameSettings.cs:43` pantalla completa estrena apagada | `:43` `public bool Fullscreen { get; set; }` → `public bool Fullscreen { get; set; } = true;` | FALLO en `VideoSettingsTests.cs:96` | `Assert.False Failure` / `Expected: False` / `Actual: True` | muerde |
| 11 | VideoSettingsTests | `DeFabrica_VentanaConLaResolucionDelProyecto` | `GameSettings.cs:49` la resolucion estrena la del viewport | `:49` `= VideoModes.Default;` → `= default;` | FALLO en `VideoSettingsTests.cs:23` | `Expected: 1280` / `Actual: 0` | muerde |
| 12 | VideoSettingsTests | `GuardarUnaResolucionInvalida_EscribeLaBase` | `GameSettingsStore.cs:22` lo escrito pasa por `Clamped` | `:22` `Serialize(settings.Clamped, Options)` → `Serialize(settings, Options)` | FALLO en `VideoSettingsTests.cs:108` | `Assert.DoesNotContain Failure: Sub-string found` / `Found: "4000"` | muerde |
| 13 | VideoSettingsTests | `UnArchivoConResolucionInvalida_VuelveALaBase` | `GameSettingsStore.cs:45` lo leido pasa por `Clamped` | `:45` `return settings?.Clamped ?? GameSettings.Default;` → `return settings ?? GameSettings.Default;` | FALLO en `VideoSettingsTests.cs:141` | `Expected: 1280x720` / `Actual: 4000x3000` | muerde |
| 14 | VideoSettingsTests | `ElTextoDeLosAjustes_LlevaLaPantallaYLaResolucion` | `GameSettings.cs:82` el texto nombra pantalla completa o resolucion | `:82` `(Fullscreen ? "pantalla completa": Resolution.ToString)` → `(Fullscreen ? Resolution.ToString: "pantalla completa")` | FALLO en `VideoSettingsTests.cs:125` | `Assert.EndsWith Failure: String end does not match` / `Expected end: "1920x1080"` | muerde |
| 15 | WorldSettingsTests | `DosSemillasDistintas_GeneranTerrenoDistinto` | `SolarSystem.cs:177` el generador recibe la semilla del mundo | `:177` `seed: Settings.TerrainSeed);` → `seed: 0);` | FALLO en `WorldSettingsTests.cs:93` | `solo cambiaron 0 de 360 muestras; diferencia total 0 m` | muerde |
| 16 | WorldSettingsTests | `DosSemillasDistintas_GeneranTerrenoDistinto` | `DefaultSolarSystem.cs:64` los ajustes del mundo llegan a la construccion | `:64` `Create(DifficultyPresets.For(settings.Difficulty), settings.TerrainSeed)` → `..., 0)` | FALLO en `WorldSettingsTests.cs:93` (y `:177`) | `solo cambiaron 0 de 360 muestras` / `Expected: 4242` / `Actual: 0` | muerde |
| 17 | WorldSettingsTests | `ElMundoSinSemilla_DejaElTerrenoDeSiempre` | `TerrainGenerator.cs:32` la semilla se combina con xor y 0 no cambia nada | `:32` `^ seed;` → `^ (seed + 1);` | FALLO en `WorldSettingsTests.cs:52` | `Expected: 1177,493066798` / `Actual: 996,62707276900005` | muerde |
| 18 | WorldSettingsTests | `ElMundoSinSemilla_DejaElTerrenoDeSiempre` | `DefaultSolarSystem.cs:50` `Create` es el mundo Normal | `:50` `For(Difficulty.Normal));` → `For(Difficulty.Hard));` | FALLO en `WorldSettingsTests.cs:62` | `Expected: 2354,9861335966038` / `Actual: 1177,4930667983019` | muerde |
| 19 | WorldSettingsTests | `ElMundoSinSemilla_DejaElTerrenoDeSiempre` | `WorldSettings.cs:38` la dificultad estrena Normal | `:38` `= Difficulty.Normal;` → `= Difficulty.Hard;` | FALLO en `WorldSettingsTests.cs:45` | `Expected: Normal` / `Actual: Hard` | muerde |
| 20 | WorldSettingsTests | `ElMundoSinSemilla_DejaElTerrenoDeSiempre` | `WorldSettings.cs:46` la semilla estrena 0 | `:46` `public int TerrainSeed { get; init; }` → `public int TerrainSeed { get; init; } = 7;` | FALLO en `WorldSettingsTests.cs:46` | `Expected: 0` / `Actual: 7` | muerde |
| 21 | WorldSettingsTests | `LaMismaSemilla_ReproduceElTerreno` | `TerrainGenerator.cs:128` el hash no depende del reloj | `:128` `return hash & 0x7FFFFFFF;` → `return (hash & 0x7FFFFFFF) ^ (int)(System.DateTime.UtcNow.Ticks & 0xFFFF);` | FALLO en `WorldSettingsTests.cs:118` (y `:52`) | `Expected: 136,662888272288` / `Actual: 332,42923751007999` | muerde |
| 22 | WorldSettingsTests | `LaDificultadDelMundo_EligeElPresetDelSistema` | `DefaultSolarSystem.cs:64` la dificultad elige el preset | `:64` `Create(DifficultyPresets.For(settings.Difficulty),...)` → `For(Ors.Core.Career.Difficulty.Normal)` | FALLO en `WorldSettingsTests.cs:138` | `Expected: Hard` / `Actual: Normal` | muerde |
| 23 | WorldSettingsTests | `LaDificultadDelMundo_EligeElPresetDelSistema` | `DefaultSolarSystem.cs:129` el sistema declara el preset que lo armo | `:129` `Difficulty = preset.Difficulty,` → `Difficulty = Difficulty.Normal,` | FALLO en `WorldSettingsTests.cs:138` | `Expected: Hard` / `Actual: Normal` | muerde |
| 24 | WorldSettingsTests | `ElMundo_ViajaConLaPartidaYSeReleeAlCargar` | `SaveGame.cs:636` la captura escribe la dificultad del mundo | `:636` `Difficulty = simulator.World.Settings.Difficulty.ToString,` → `Difficulty = "Normal",` | FALLO en `WorldSettingsTests.cs:176` | `Expected: Hard` / `Actual: Normal` | muerde |
| 25 | WorldSettingsTests | `ElMundo_ViajaConLaPartidaYSeReleeAlCargar` | `SaveGame.cs:637` la captura escribe la semilla del mundo | `:637` `TerrainSeed = simulator.World.Settings.TerrainSeed,` → `TerrainSeed = 0,` | FALLO en `WorldSettingsTests.cs:177` | `Expected: 4242` / `Actual: 0` | muerde |
| 26 | WorldSettingsTests | `ElMundo_ViajaConLaPartidaYSeReleeAlCargar` | `DefaultSolarSystem.cs:129` la semilla llega a `Settings` del sistema | `:129` `TerrainSeed = terrainSeed },` → `TerrainSeed = 0 },` | FALLO en `WorldSettingsTests.cs:177` | `Expected: 4242` / `Actual: 0` | muerde |
| 27 | WorldSettingsTests | `ElMundo_ViajaConLaPartidaYSeReleeAlCargar` | `SaveGame.cs:829` la lectura trae la dificultad | `:829` `Difficulty = difficulty,` → `Difficulty = Ors.Core.Career.Difficulty.Normal,` | FALLO en `WorldSettingsTests.cs:176` | `Expected: Hard` / `Actual: Normal` | muerde |
| 28 | WorldSettingsTests | `ElMundo_ViajaConLaPartidaYSeReleeAlCargar` | `SaveGame.cs:830` la lectura trae la semilla | `:830` `TerrainSeed = save.World.TerrainSeed,` → `TerrainSeed = 0,` | FALLO en `WorldSettingsTests.cs:177` | `Expected: 4242` / `Actual: 0` | muerde |
| 29 | WorldSettingsTests | `UnaPartidaSinMundo_LeeElMundoPorDefecto` | `SaveGame.cs:263` sin bloque de mundo no se escribe el campo | `:263` `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]` → `[JsonIgnore(Condition = JsonIgnoreCondition.Never)]` | FALLO en `WorldSettingsTests.cs:212` | `Assert.DoesNotContain Failure: Sub-string found` / `Found: ""World""` | muerde |
| 30 | WorldSettingsTests | `UnaPartidaSinMundo_LeeElMundoPorDefecto` | `WorldSettings.cs:35` `Default` es Normal con semilla 0 | `:35` `= new;` → `= new { TerrainSeed = 1 };` | FALLO en `WorldSettingsTests.cs:218` | `Expected: 0` / `Actual: 1` | muerde |
| 31 | WorldSettingsTests | `UnMundoIlegible_SeRechazaAlReleerlo` | `SaveGame.cs:823` la dificultad desconocida se rechaza | `:823` `throw new SaveGameException(` del bloque de dificultad → `System.GC.KeepAlive(` | FALLO en `WorldSettingsTests.cs:239` | `Assert.Throws Failure: No exception was thrown` / `Expected: typeof(Ors.Core.Persistence.SaveGameException)` | muerde |
| 32 | WorldSettingsTests | `UnMundoIlegible_SeRechazaAlReleerlo` | `SaveGame.cs:824` el mensaje nombra la dificultad leida | `:824` `'{save.World.Difficulty}', que no existe` → `que no existe` | FALLO en `WorldSettingsTests.cs:241` | `Expected: ···"clara la dificultad 'Imposible', que no e"···` / `Actual: ···"clara la dificultad que no existe en esta"···` | muerde |
| 33 | WorldSettingsTests | `UnaDificultadNumericaDesconocida_SeRechaza` | `SaveGame.cs:821` `Enum.IsDefined` rechaza el numero que no es preset | `:821` se elimina `\|\| !Enum.IsDefined(difficulty)` | FALLO en `WorldSettingsTests.cs:254` | `Assert.Throws Failure: No exception was thrown` / `Expected: typeof(Ors.Core.Persistence.SaveGameException)` | muerde |
| 34 | WorldSettingsTests | `UnBloqueDeMundoQueNoEsObjeto_SeRechaza` | `SaveGame.cs:798` un bloque de mundo que no es objeto no es JSON valido | `:798` `"La partida guardada no es JSON valido."` → `"La partida guardada esta vacia."` | FALLO en `WorldSettingsTests.cs:270` | `Expected: "La partida guardada no es JSON valido."` / `Actual: "La partida guardada esta vacia."` | muerde |
| 35 | WorldSettingsTests | `UnaPartidaNula_SeRechazaComoVacia` | `SaveGame.cs:801` una partida nula se rechaza como vacia | `:801` `if (save is null)` → `if (false)` | FALLO en `WorldSettingsTests.cs:278` | `Assert.Throws Failure: Exception type was not an exact match` / `Actual: typeof(System.NullReferenceException)` | muerde |

## Las cinco ramas que no cayeron y su aserción

Cinco mutaciones dejaron la suite en verde (`exit=0`, 8 y 7 pruebas) antes de
escribir la aserción. Todas se volvieron a correr contra el archivo de prueba
final: las cinco estan en la tabla, en rojo.

| rama | aserción agregada | por qué no caía |
|---|---|---|
| `GameSettings.cs:82` texto de los ajustes | `VideoSettingsTests.cs:113-127` `ElTextoDeLosAjustes_LlevaLaPantallaYLaResolucion` | ninguna prueba leia `ToString` |
| `GameSettingsStore.cs:22` `ToJson` recorta | `VideoSettingsTests.cs:101-110` `GuardarUnaResolucionInvalida_EscribeLaBase` | todas las pruebas guardaban ajustes validos |
| `SaveGame.cs:821` `Enum.IsDefined` | `WorldSettingsTests.cs:247-259` `UnaDificultadNumericaDesconocida_SeRechaza` | el unico nombre invalido de las pruebas (`"Imposible"`) ya muere en `Enum.TryParse` |
| `SaveGame.cs:798` mensaje de JSON invalido | `WorldSettingsTests.cs:262-271` `UnBloqueDeMundoQueNoEsObjeto_SeRechaza` | ninguna prueba pasaba un bloque de mundo que no fuera objeto |
| `SaveGame.cs:801` partida nula | `WorldSettingsTests.cs:274-281` `UnaPartidaNula_SeRechazaComoVacia` | ninguna prueba pasaba el texto `null` |

## Equivalentes por dominio

Una mutacion deja la suite en verde y no se persigue con aserciones:

| mutación | rama | verde observado |
|---|---|---|
| `TerrainGenerator.cs:32` `_seed = StableHash(bodyCodeName) ^ seed;` → `... + seed;` | la xor con 0 | `Correctas! - Con error: 0, Superado: 7, Omitido: 0, Total: 7` |

La regla que las pruebas fijan es doble: la semilla 0 tiene que dar el terreno de
siempre y dos semillas distintas tienen que dar relieves distintos. La suma
cumple las dos (`+ 0` es identidad, `1 != 2`) y por eso no hay aserción que la
distinga de la xor sin fijar las alturas literales de una semilla que no es 0.
Lo que la xor aporta sobre la suma es no arrastrar acarreo, y eso es una
propiedad del hash, no del ajuste de mundo: no se audita aca.

## Lo que estas pruebas no cubren

- `GameSettingsStore.FromJson` con JSON roto (`GameSettingsStore.cs:47`) y
  `Load` con archivo ilegible (`:65`) son del mismo archivo pero de otro frente.
  Hay pruebas que pasan esas dos entradas
  (`UnArchivoRoto_DevuelveLosValoresDeFabrica` y
  `UnArchivoInexistente_DevuelveLosValoresDeFabrica`, de `GameSettingsTests`),
  pero este informe no les pone fila: lo que se audita aca es el recorte de video.
- `SolarSystem.GetTerrain` cachea el generador por cuerpo (`SolarSystem.cs:171`):
  ninguna fila de este informe la cubre. `TerrainCacheTests` mira el cache de
  tramos (`GetTerrainChunk`), no el de generadores.
- `WorldSettingsTests` no prueba resolucion, escala libre ni cantidad de cuerpos:
  el nucleo no los parametriza (ver el fragmento de documentacion de la unidad).
- La semilla cambia el relieve por dos canales (`TerrainGenerator.cs:55` y
  `:111`); mutar uno solo deja el otro en pie y el terreno sigue cambiando. Los
  dos canales son redundancia buscada, no una rama con dos resultados: la fila 17
  fija el resultado (semilla 0 = ancla literal) y la 21 la reproducibilidad.

## Evidencia literal

Línea base antes de tocar nada:

`text
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj
  Correctas! - Con error:     0, Superado:   863, Omitido:     0, Total:   863, Duración: 1 s
pwsh tools/cobertura-mutacion.ps1
   suites con auditoria: 109 / 111
   suites sin auditoria: 2
     1. VideoSettingsTests (8)
     2. WorldSettingsTests (7)
`

Las cinco ramas que no caían, con la mutación puesta y la aserción todavía sin
escribir:

`text
V11  ToJson sin Clamped              exit=0  Correctas! - Con error: 0, Superado: 8, Total: 8
V14  ToString con los dos textos cambiados  exit=0  Correctas! - Con error: 0, Superado: 8, Total: 8
W18  Enum.IsDefined eliminado        exit=0  Correctas! - Con error: 0, Superado: 7, Total: 7
W20  mensaje de JSON invalido        exit=0  Correctas! - Con error: 0, Superado: 7, Total: 7
W21  guarda de la partida nula       exit=0  Correctas! - Con error: 0, Superado: 7, Total: 7
`

Cierre, sin mutaciones y tras `-t:Rebuild`:

`text
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --no-build
  Correctas! - Con error:     0, Superado:   868, Omitido:     0, Total:   868, Duración: 1 s
`

## `src/` idéntico

`text
src, 98 archivos.cs, SHA-256 agregado antes de la primera mutación: 146C1A808037C700B899EC3FFCA6B9984CA2A3210A88DFD6C811847E0C62E061
src, 98 archivos.cs, SHA-256 agregado al cerrar:                    146C1A808037C700B899EC3FFCA6B9984CA2A3210A88DFD6C811847E0C62E061
Ors.Core.dll antes de la primera mutación:                           46CAEE248F8C916CACD451BA4CA9CA2BB310212F76A9A72B3009EBBC1B1581D0
Ors.Core.dll tras -t:Rebuild (y con la suite en 868):                46CAEE248F8C916CACD451BA4CA9CA2BB310212F76A9A72B3009EBBC1B1581D0
`

El agregado es el SHA-256 de la concatenacion, en orden de ruta, de los SHA-256
en hexadecimal de cada `.cs` de `src/` (sin `bin/` ni `obj/`). Cada una de las 46
restauraciones comparo ademas el SHA-256 del archivo restaurado contra el
contenido leido antes de mutar: 46 identicas. La DLL recompilada desde cero
coincide con la de antes de la primera mutacion, asi que el binario del cierre no
viene de una fuente mutada.

## Cierre del indice

`pwsh tools/cobertura-mutacion.ps1`, sin `-Actualizar`, al cerrar:

`text
   suites con auditoria: 111 / 111
   suites sin auditoria: 0
   pruebas auditadas: 300 de 868 (34,6 %)
   veredictos (filas): muerde 427 | diente corto 8 | no muerde 23 | sin clasificar 10
   filas de hueco: 41  ->  abiertas 0 | cerradas despues 41
`

El bloque de huecos abiertos, tal como lo imprime el script:

`text
== Huecos abiertos (0)

`
