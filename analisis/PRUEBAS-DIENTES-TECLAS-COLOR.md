# Pruebas dientes de teclas y color por pieza

Item 409. `KeyBindingsTests` (12 pruebas, item 407) y `PartColorTests` (5,
item 408) eran las dos suites sin fila de auditoria en
`tools/cobertura-mutacion.ps1` (107 de 109). Pasan a **23 y 8 pruebas**: las 14
nuevas cierran las 20 ramas que ninguna prueba miraba. Con este informe las dos
suites entran al indice: **109 de 109** y los huecos abiertos siguen en **0**.

Metodo por fila: (1) una edicion de una linea en `src/`; (2) `dotnet build
tests/Ors.Core.Tests/Ors.Core.Tests.csproj -t:Rebuild` y `dotnet test
--no-build --filter "FullyQualifiedName~<suite>"` (el `-t:Rebuild` es
obligatorio: `Copy-Item` devuelve la fecha vieja al archivo restaurado y MSBuild
saltea la compilacion); (3) restauracion por copia byte a byte y comparacion de
SHA-256 contra el archivo leido antes de mutar. **43 mutaciones distintas, 97
aplicaciones y 97 restauraciones con SHA-256 identico.** Las filas se volvieron a
correr contra el archivo de prueba final, asi que todas las lineas citadas son
las del arbol que queda.

## Tabla

`rama` es la rama del nucleo que la prueba mira; `corrida` cita la linea de la
aserción que fallo, con el archivo de prueba final.

| # | suite | prueba | rama | mutación | corrida | rojo observado | veredicto |
|---|---|---|---|---|---|---|---|
| 1 | KeyBindingsTests | `LasTeclasDeFabrica_SonLasEscritas` | `KeyBindings.cs:64` entrada de `TimeWarpUp` en `Factory` | `:64` `[KeyAction.TimeWarpUp] = "T",` → `= "Q",` | FALLO en `:21` | `Expected: "T"` / `Actual: "Q"` | muerde |
| 2 | KeyBindingsTests | `LasTeclasDeFabrica_SonLasEscritas` | `KeyBindings.cs:108` tecla de fabrica por accion suelta | `:108` `=> Factory[action];` → `=> Factory[KeyAction.TimeWarpUp];` | FALLO en `:55` | `Expected: "F5"` / `Actual: "T"` | muerde |
| 3 | KeyBindingsTests | `UnaTeclaEnBlanco_DevuelveLaDeFabrica` | `KeyBindings.cs:114` una tecla en blanco cae a la fabrica | `:114` `!string.IsNullOrWhiteSpace(key)` → `!string.IsNullOrEmpty(key)` | FALLO en `:241` | `Expected: "T"` / `Actual: " "` | muerde |
| 4 | KeyBindingsTests | `UnaTeclaEnBlanco_DevuelveLaDeFabrica` | `KeyBindings.cs:116` una accion ausente cae a *su* tecla de fabrica | `:116` `: Factory[action];` → `: Factory[KeyAction.TimeWarpUp];` | FALLO en `:242` | `Expected: "F5"` / `Actual: "T"` | muerde |
| 5 | KeyBindingsTests | `UnMapaSinDiccionario_SigueRespondiendoConLaFabrica` | `KeyBindings.cs:112` guarda del diccionario nulo en `KeyFor` | `:112-113` `=> Bindings is not null && Bindings.TryGetValue(...)` → `=> Bindings!.TryGetValue(...)` | FALLO en `:252` | `System.NullReferenceException: Object reference not set to an instance of an object.` | muerde |
| 6 | KeyBindingsTests | `UnMapaSinDiccionario_SigueRespondiendoConLaFabrica` | `KeyBindings.cs:133` `Bindings ??= Defaults;` en `TryBind` | `:133` se elimina la guarda | FALLO en `:253` | `System.NullReferenceException: Object reference not set to an instance of an object.` | muerde |
| 7 | KeyBindingsTests | `UnMapaSinDiccionario_SigueRespondiendoConLaFabrica` | `KeyBindings.cs:154` `Bindings ??= Defaults;` en `Reset` | `:154` se elimina la guarda | FALLO en `:257` | `System.NullReferenceException: Object reference not set to an instance of an object.` | muerde |
| 8 | KeyBindingsTests | `Remapear_RechazaUnaTeclaVacia` | `KeyBindings.cs:128` rechazo de la tecla vacia | `:128` `IsNullOrWhiteSpace(key)` → `IsNullOrEmpty(key)` | FALLO en `:94` | `Assert.False Failure` / `Expected: False` / `Actual: True` | muerde |
| 9 | KeyBindingsTests | `Remapear_ConTeclaVacia_NombraLaMismaAccion` | `KeyBindings.cs:126` el conflicto arranca nombrando la misma accion | `:126` `conflict = action;` → `conflict = default;` | FALLO en `:285` | `Expected: Save` / `Actual: TimeWarpUp` | muerde |
| 10 | KeyBindingsTests | `Remapear_AlaMismaTecla_NoEsConflicto` | `KeyBindings.cs:137` la accion no compite consigo misma | `:137` `if (other != action &&...)` → `if (...)`, se elimina `other != action` | FALLO en `:270` | `Assert.True Failure` / `Expected: True` / `Actual: False` | muerde |
| 11 | KeyBindingsTests | `Remapear_RechazaLaTeclaQueYaUsaOtraAccion` | `KeyBindings.cs:137` la comparacion de tecla repetida | `:137` se agrega `&& bound.Length > 100` al `if` | FALLO en `:78` | `Assert.False Failure` / `Expected: False` / `Actual: True` | muerde |
| 12 | KeyBindingsTests | `Remapear_UnaAccion_NoTocaLasDemas` | `KeyBindings.cs:144` el alta escribe la tecla pedida | `:144` `Bindings[action] = key;` → `Bindings[action] = DefaultKeyFor(action);` | FALLO en `:66` | `Expected: "Z"` / `Actual: "T"` | muerde |
| 13 | KeyBindingsTests | `Reset_VuelveALaTeclaDeFabrica` | `KeyBindings.cs:155` `Reset` escribe la tecla de fabrica | `:155` `Bindings[action] = Factory[action];` → `Bindings[action] = Bindings[action];` | FALLO en `:106` | `Expected: "T"` / `Actual: "Z"` | muerde |
| 14 | KeyBindingsTests | `ResetAll_VuelveTodasLasAccionesALaFabrica` | `KeyBindings.cs:159` `ResetAll` reconstruye el mapa entero | `:159` `Bindings = Defaults;` → `Bindings = Bindings;` | FALLO en `:298` | `Expected: "T"` / `Actual: "Z"` | muerde |
| 15 | KeyBindingsTests | `UnArchivoParcial_CompletaLasAccionesQueFaltan` | `KeyBindings.cs:177` la accion ausente se completa con la fabrica | `:177` `: Factory[action];` → `: string.Empty;` | FALLO en `:311` | `Expected: "Z"` / `Actual: "T"` | muerde |
| 16 | KeyBindingsTests | `UnaTeclaConEspacios_SeRecortaAlCargar` | `KeyBindings.cs:176` la tecla guardada se recorta | `:176` `? stored.Trim` → `? stored` | FALLO en `:323` | `Expected: "Z"` / `Actual: " Z "` | muerde |
| 17 | KeyBindingsTests | `UnArchivoConDosAccionesEnLaMismaTecla_VuelveALaFabrica` | `KeyBindings.cs:179` la repeticion devuelve el mapa entero a fabrica | `:179` `if (!used.Add(key))` → `if (false)` | FALLO en `:202` | `Expected: "T"` / `Actual: "Z"` | muerde |
| 18 | KeyBindingsTests | `ElJson_LlevaLaVersionDelFormato` | `KeyBindings.cs:187` el mapa recortado lleva la version actual | `:187` `Version = CurrentVersion` → `Version = 0` | FALLO en `:131` | `Assert.Contains Failure: Sub-string not found` / `Not found: ""Version": 1"` | muerde |
| 19 | KeyBindingsTests | `UnArchivoVacio_LanzaConSuMotivo` | `KeyBindingsStore.cs:47` guarda del texto vacio | `:47` `IsNullOrWhiteSpace(json)` → `json is null` | FALLO en `:333` | `Expected: "El archivo de teclas esta vacio."` / `Actual: "El archivo de teclas no es JSON valido."` | muerde |
| 20 | KeyBindingsTests | `UnArchivoRoto_DevuelveLasTeclasDeFabrica` | `KeyBindingsStore.cs:58` el `JsonException` se envuelve | `:58` `catch (JsonException error)` → `catch (JsonException error) when (false)` | FALLO en `:180` | `System.Text.Json.JsonException: 'e' is an invalid start of a property name. Expected a '"'. Path: $ / LineNumber: 0 / BytePositionInLine: 2.` | muerde |
| 21 | KeyBindingsTests | `UnDocumentoNulo_LanzaComoVacio` | `KeyBindingsStore.cs:63` documento nulo | `:63` `if (loaded is null)` → `if (false)` | FALLO en `:341` | `Assert.Throws Failure: Exception type was not an exact match` / `Expected: typeof(Ors.Core.Settings.KeyBindingsException)` / `Actual: typeof(System.NullReferenceException)` | muerde |
| 22 | KeyBindingsTests | `UnaVersionDesconocida_SeRechaza` | `KeyBindingsStore.cs:68` version distinta de la compilada | `:68` `if (loaded.Version != KeyBindings.CurrentVersion)` → `if (false)` | FALLO en `:140` | `Assert.Throws Failure: No exception was thrown` / `Expected: typeof(Ors.Core.Settings.KeyBindingsException)` | muerde |
| 23 | KeyBindingsTests | `UnaVersionDesconocida_SeRechaza` | `KeyBindingsStore.cs:70` el mensaje nombra la version leida | `:70` `$"Version de teclas {loaded.Version} no soportada "` → `"Version de teclas no soportada "` | FALLO en `:144` | `Expected: "Version de teclas 99 no soportada (se esp"···` / `Actual: "Version de teclas no soportada (se espera"···` | muerde |
| 24 | KeyBindingsTests | `UnArchivoConDosAccionesEnLaMismaTecla_VuelveALaFabrica` | `KeyBindingsStore.cs:75` lo leido pasa por `Clamped` | `:75` `return loaded.Clamped;` → `return loaded;` | FALLO en `:202` | `Expected: "T"` / `Actual: "Z"` | muerde |
| 25 | KeyBindingsTests | `UnArchivoBloqueado_DevuelveLasTeclasDeFabrica` | `KeyBindingsStore.cs:101` archivo ilegible vuelve a fabrica | `:101` `error is KeyBindingsException or IOException or UnauthorizedAccessException` → `error is KeyBindingsException` | FALLO en `:359` | `System.IO.IOException: The process cannot access the file '%LOCALAPPDATA%\Temp\ors-teclas-5258dc07c2fb4858a0ae36cc11b5dd5d.json' because it is being used by another process.` | muerde |
| 26 | KeyBindingsTests | `GuardarUnMapaIncompleto_EscribeLaTablaCompleta` | `KeyBindingsStore.cs:41` lo escrito pasa por `Clamped` | `:41` `Serialize(bindings.Clamped, Options)` → `Serialize(bindings, Options)` | FALLO en `:389` | `Assert.Contains Failure: Sub-string not found` / `Not found: ""Save": "F5""` | muerde |
| 27 | PartColorTests | `ElTextoDelColor_SeLeeConSuFormaExacta` | `PartColor.cs:30` el texto mide siete | `:30` `span.Length != 7` → `span.Length != 6` | FALLO en `:165` | `Assert.True Failure` / `Expected: True` / `Actual: False` | muerde |
| 28 | PartColorTests | `ElTextoDelColor_SeLeeConSuFormaExacta` | `PartColor.cs:30` el primer caracter es el numeral | `:30` `if (span.Length != 7 \|\| span[0] != '#')` → `if (span.Length != 7)` | FALLO en `:172` | `Assert.False Failure` / `Expected: False` / `Actual: True` | muerde |
| 29 | PartColorTests | `ElTextoDelColor_SeLeeConSuFormaExacta` | `PartColor.cs:37` los seis digitos son hexadecimales | `:37` `NumberStyles.HexNumber` → `NumberStyles.Integer` | FALLO en `:165` | `Assert.True Failure` / `Expected: True` / `Actual: False` | muerde |
| 30 | PartColorTests | `ElTextoDelColor_SeLeeConSuFormaExacta` | `PartColor.cs:28` el texto se recorta antes de medir | `:28` `hex.AsSpan.Trim` → `hex.AsSpan` | FALLO en `:165` | `Assert.True Failure` / `Expected: True` / `Actual: False` | muerde |
| 31 | PartColorTests | `DosPiezasDelMismoTipo_ConservanColoresDistintos` | `PartColor.cs:45` el rojo son los bits 16-23 | `:45` `(value >> 16)` → `(value >> 8)` | FALLO en `:80` | `Expected: PartColor { R = 28, G = 94, B = 186 }` / `Actual: PartColor { R = 94, G = 94, B = 186 }` | muerde |
| 32 | PartColorTests | `DosPiezasDelMismoTipo_ConservanColoresDistintos` | `PartColor.cs:46` el verde son los bits 8-15 | `:46` `(value >> 8)` → `(value >> 16)` | FALLO en `:80` | `Expected: PartColor { R = 28, G = 94, B = 186 }` / `Actual: PartColor { R = 28, G = 28, B = 186 }` | muerde |
| 33 | PartColorTests | `DosPiezasDelMismoTipo_ConservanColoresDistintos` | `PartColor.cs:47` el azul son los bits 0-7 | `:47` `value & 0xFF` → `value & 0x0F` | FALLO en `:80` | `Expected: PartColor { R = 28, G = 94, B = 186 }` / `Actual: PartColor { R = 28, G = 94, B = 10 }` | muerde |
| 34 | PartColorTests | `ElTextoDelColor_EsCanonicoYVuelveAEntrar` | `PartColor.cs:52` el texto canonico es mayuscula | `:52` `{R:X2}{G:X2}{B:X2}` → `{R:x2}{G:x2}{B:x2}` | FALLO en `:152` | `Expected: "#1C5EBA"` / `Actual: "#1c5eba"` | muerde |
| 35 | PartColorTests | `DosPiezasDelMismoTipo_ConservanColoresDistintos` | `PartColor.cs:52` el orden es rojo, verde, azul | `:52` `#{R:X2}{G:X2}{B:X2}` → `#{G:X2}{R:X2}{B:X2}` | FALLO en `:80` | `Expected: PartColor { R = 28, G = 94, B = 186 }` / `Actual: PartColor { R = 94, G = 28, B = 186 }` | muerde |
| 36 | PartColorTests | `ClonarUnaPieza_ConservaSuColorPropio` | `PartInstance.cs:194` la copia conserva el color propio | `:194` `CustomColor = CustomColor,` → `CustomColor = null,` | FALLO en `:187` | `Expected: PartColor { R = 28, G = 94, B = 186 }` / `Actual: null` | muerde |
| 37 | PartColorTests | `UnaPiezaSinColorPropio_NoEscribeElCampoYVuelveSinColor` | `SaveGame.cs:415` sin color propio no se escribe el campo | `:415` `part.CustomColor?.ToHex` → `(part.CustomColor ?? default).ToHex` | FALLO en `:112` | `Assert.DoesNotContain Failure: Sub-string found` / `Found: "CustomColor"` | muerde |
| 38 | PartColorTests | `UnColorPorPieza_SobreviveAlGuardadoDeLaPartida` | `SaveGame.cs:561` la partida restaura el color de cada pieza | `:561` `part.CustomColor = ParseColor(saved.DefinitionId, customColor);` → `part.CustomColor = default;` | FALLO en `:62` | `Expected: PartColor { R = 28, G = 94, B = 186 }` / `Actual: null` | muerde |
| 39 | PartColorTests | `UnColorIlegible_SeRechazaAlCargar` | `VesselDesignStore.cs:48` el plano escribe el color | `:48` `CustomColor = part.CustomColor?.ToHex,` → `CustomColor = null,` | FALLO en `:141` | `Assert.Throws Failure: No exception was thrown` / `Expected: typeof(Ors.Core.Persistence.DesignException)` | muerde |
| 40 | PartColorTests | `ElPlanoDeLaNave_ConservaElColorDeCadaPieza` | `VesselDesignStore.cs:117` el plano restaura el color | `:117` `part.CustomColor = color;` → `part.CustomColor = default;` | FALLO en `:99` | `Expected: PartColor { R = 217, G = 38, B = 51 }` / `Actual: null` | muerde |

## Las ramas que no caían y su aserción

Veinte mutaciones dejaron la suite en verde (`exit=0`, 12 y 5 pruebas, el tamaño
de entonces) antes de escribir la aserción. Todas se volvieron a correr contra
el archivo de prueba final: las veinte estan en la tabla, en rojo.

| # | rama | aserción agregada | por qué no caía |
|---|---|---|---|
| 2 | `KeyBindings.cs:108` tecla de fabrica suelta | `KeyBindingsTests.cs:54-55` `DefaultKeyFor` de `TimeWarpUp` y de `Save` | ninguna prueba consultaba la tabla por accion suelta |
| 5 | `KeyBindings.cs:112` guarda del diccionario nulo | `KeyBindingsTests.cs:250-252` `new KeyBindings { Bindings = null! }` y `KeyFor` | ninguna prueba vaciaba el diccionario |
| 3 | `KeyBindings.cs:114` tecla en blanco | `KeyBindingsTests.cs:238-241` el mapa guarda `"   "` en `TimeWarpUp` | ninguna prueba dejaba una tecla en blanco adentro del mapa |
| 4 | `KeyBindings.cs:116` accion ausente | `KeyBindingsTests.cs:239-242` `Save` se quita del mapa | todas las pruebas construian el mapa completo |
| 9 | `KeyBindings.cs:126` conflicto inicial | `KeyBindingsTests.cs:282-285` `TryBind(Save, "   ", out conflict)` | la unica prueba de tecla vacia usaba la sobrecarga que descarta el conflicto |
| 6 | `KeyBindings.cs:133` guarda de `TryBind` | `KeyBindingsTests.cs:250-253` idem fila 5, sobre `TryBind` | idem fila 5 |
| 7 | `KeyBindings.cs:154` guarda de `Reset` | `KeyBindingsTests.cs:256-258` idem fila 5, sobre `Reset` | idem fila 5 |
| 10 | `KeyBindings.cs:137` la accion no compite consigo misma | `KeyBindingsTests.cs:268-270` `TryBind(TimeWarpUp, "T")` | ninguna prueba ataba una accion a su propia tecla |
| 14 | `KeyBindings.cs:159` `ResetAll` | `KeyBindingsTests.cs:292-299` dos remapeos y `ResetAll` | `ResetAll` no se ejercia desde ninguna prueba |
| 15 | `KeyBindings.cs:177` accion ausente en `Clamped` | `KeyBindingsTests.cs:307-312` archivo con una sola accion | todos los archivos de prueba traian las 29 acciones |
| 16 | `KeyBindings.cs:176` recorte de la tecla | `KeyBindingsTests.cs:321-323` `" Z "` en el archivo | ninguna tecla guardada traia espacios |
| 19 | `KeyBindingsStore.cs:47` texto vacio | `KeyBindingsTests.cs:331-333` `FromJson("   ")` y su mensaje | solo se miraba el tipo de excepcion, no el motivo |
| 21 | `KeyBindingsStore.cs:63` documento nulo | `KeyBindingsTests.cs:341-343` `FromJson("null")` | ninguna prueba pasaba el documento nulo |
| 23 | `KeyBindingsStore.cs:70` mensaje de version | `KeyBindingsTests.cs:144-146` el mensaje completo | idem fila 19: el numero no se miraba |
| 25 | `KeyBindingsStore.cs:101` `IOException` | `KeyBindingsTests.cs:355-361` archivo abierto con `FileShare.None` | ninguna prueba hacia ilegible un archivo que existe |
| 26 | `KeyBindingsStore.cs:41` `ToJson` recorta | `KeyBindingsTests.cs:379-392` mapa con una sola accion | todas las pruebas serializaban un mapa completo |
| 28 | `PartColor.cs:30` numeral | `PartColorTests.cs:172` `"x1C5EBA"`: `"azul"` muere antes, en el largo | el unico texto ilegible de las pruebas media cuatro caracteres |
| 30 | `PartColor.cs:28` recorte | `PartColorTests.cs:165` `"  #1C5EBA "` | ningun texto de color de las pruebas traia espacios |
| 34 | `PartColor.cs:52` mayusculas | `PartColorTests.cs:152-153` los dos literales `#RRGGBB` | la ida y vuelta compara contra el mismo `ToHex`, que se movia con el |
| 36 | `PartInstance.cs:194` copia | `PartColorTests.cs:181-187` `Clone` de un tanque azul | ninguna prueba clonaba una pieza |

## Equivalentes por dominio

Tres mutaciones dejan la suite en verde y no se persiguen con aserciones:

| mutación | rama | verde observado |
|---|---|---|
| `KeyBindingsStore.cs:91` `if (string.IsNullOrWhiteSpace(path) \|\| !File.Exists(path))` → `if (!File.Exists(path))` | la ruta en blanco: `File.Exists("")` ya es falso, asi que `Load` devuelve la fabrica igual; la clausula solo evita el `ArgumentException` de `File.ReadAllText` para una ruta que de todos modos no existe | `Correctas! - Con error: 0, Superado: 23, Omitido: 0, Total: 23` |
| `PartColor.cs:23` `IsNullOrWhiteSpace(hex)` → `IsNullOrEmpty(hex)` | el texto en blanco: se recorta a largo 0 y muere en la regla del largo (`:30`); el nulo lo ataja igual | `Correctas! - Con error: 0, Superado: 8, Omitido: 0, Total: 8` |
| `PartColor.cs:45` `(byte)((value >> 16) & 0xFF)` → `(byte)(value >> 16)` | la mascara del rojo: `value` sale de `span.Slice(1, 6)` y no pasa de `0xFFFFFF`, asi que `>> 16` ya da 8 bits | `Correctas! - Con error: 0, Superado: 8, Omitido: 0, Total: 8` |

## Lo que estas pruebas no cubren

- `KeyMap.ActionFor` (`game/Scripts/KeyMap.cs:63`) traduce tecla fisica a accion
  y vive en la capa Godot: `KeyBindingsTests` es una suite del nucleo y no puede
  nombrar `Godot.Key`. Su guarda es la bandera de escena
  `game/Scripts/SelfTest.Flight.cs:2034`, que no entra en `--list-tests`.
- `WorldRenderer.PartColorOf` (`game/Scripts/WorldRenderer.cs:560-563`), la
  regla de color efectivo (instancia antes que catalogo), tambien es de la capa
  Godot. La cubre la escena `game/Scripts/SelfTest.Color.cs:119-121`
  (`colores_propios` y `usa_catalogo` del `COLORTEST`). El nucleo aporta las dos
  mitades por separado: el color propio por instancia (fila 36) y la categoria
  del catalogo en `PartDefinition`.
- La copia de `Factory` en `Defaults` no se audito: compartir el diccionario de
  fabrica solo se distingue si un remapeo corre antes de mirar la tabla, y el
  orden de las pruebas del runner no lo garantiza.
- `PartInstance.CustomColor` no tiene regla propia aparte de la copia (fila 36):
  el campo es el estado que las otras seis filas de color escriben y leen.

## Evidencia literal

Línea base antes de tocar nada:

`text
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj
  Correctas! - Con error:     0, Superado:   834, Omitido:     0, Total:   834, Duración: 1 s
pwsh tools/cobertura-mutacion.ps1
   suites con auditoria: 107 / 109
   suites sin auditoria: 2
     1. KeyBindingsTests (12)
     2. PartColorTests (5)
`

Las veinte ramas que no caían, con la mutación puesta y la aserción todavía sin
escribir (suite de 12 y de 5 pruebas, `exit=0` es la salida del driver: ninguna
prueba en rojo):

`text
K2  DefaultKeyFor                exit=0
K3  KeyFor sin diccionario       exit=0
K4  KeyFor tecla en blanco       exit=0
K5  KeyFor accion ausente        exit=0
K7  conflicto inicial            exit=0
K8  TryBind sin diccionario      exit=0
K8b Reset sin diccionario        exit=0
K9  conflicto contra si misma    exit=0
K13 ResetAll                     exit=0
K14 Clamped accion ausente       exit=0
K15 Clamped sin recorte          exit=0
S1  FromJson vacio               exit=0
S3  FromJson documento nulo      exit=0
S5  mensaje de version           exit=0
S7  Load captura IOException     exit=0
S8  ToJson Clamped               exit=0
P3  TryParse numeral             exit=0
P5  TryParse recorte             exit=0
P9  ToHex mayusculas             exit=0
C1  Clone conserva el color      exit=0
`

Cierre, sin mutaciones y tras `-t:Rebuild`:

`text
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --no-build
  Correctas! - Con error:     0, Superado:   848, Omitido:     0, Total:   848, Duración: 1 s
`

## `src/` idéntico

`text
src, 96 archivos.cs, SHA-256 agregado antes de la primera mutación: 7994253FD8910EA4470FEF45C098FAFB72336BBD321BE9E33497E0F47A602E6E
src, 96 archivos.cs, SHA-256 agregado al cerrar:                    7994253FD8910EA4470FEF45C098FAFB72336BBD321BE9E33497E0F47A602E6E
Ors.Core.dll antes de la primera mutación:                          3465D9865A2CAEF764416FBA207B13174CD151167635013F9DCB553A281C9E4E
Ors.Core.dll tras -t:Rebuild (y con la suite en 848):               3465D9865A2CAEF764416FBA207B13174CD151167635013F9DCB553A281C9E4E
`

El agregado es el SHA-256 de la concatenacion, en orden de ruta, de los SHA-256
en hexadecimal de cada `.cs` de `src/` (sin `bin/` ni `obj/`). Cada una de las 97
restauraciones comparo ademas el SHA-256 del archivo restaurado contra el
contenido leido antes de mutar: 97 identicas. La DLL recompilada desde cero
coincide con la de antes de la primera mutacion, asi que el binario del cierre no
viene de una fuente mutada.

## Cierre del indice

`pwsh tools/cobertura-mutacion.ps1`, sin `-Actualizar`, al cerrar:

`text
   suites con auditoria: 109 / 109
   suites sin auditoria: 0
   pruebas auditadas: 280 de 848 (33,0 %)
   veredictos (filas): muerde 392 | diente corto 8 | no muerde 23 | sin clasificar 10
   filas de hueco: 41  ->  abiertas 0 | cerradas despues 41
`

El bloque de huecos abiertos, tal como lo imprime el script:

`text
== Huecos abiertos (0)

`

Las 40 filas de este informe entran como `muerde`: `muerde` pasa de 352 a 392 y
los huecos abiertos siguen en 0. `pruebas auditadas` pasa de 252 a 280 porque
entran 28 claves nuevas (20 de `KeyBindingsTests`, 8 de `PartColorTests`) y la
suite suma 14 pruebas.

## Key Learnings

- El `-t:Rebuild` no es opcional en una auditoria por mutacion con restauracion
  por copia: `Copy-Item` deja la fecha vieja en el archivo restaurado, MSBuild lo
  da por compilado y la corrida siguiente mide la DLL mutada (aca hizo fallar una
  prueba de plano que estaba verde).
- Una prueba de ida y vuelta no vigila el texto del archivo: con `ToHex` en
  minusculas o con dos canales cambiados de lugar, el guardar y cargar sigue
  cerrando consigo mismo. El literal `#1C5EBA` es la unica aserción que lo fija.
- La guarda que no se ejerce es la que no existe: `Bindings ??= Defaults`,
  `conflict = action` y el recorte de la tecla solo muerden con el estado exacto
  que ninguna prueba producia (diccionario nulo, tecla vacia, `" Z "`).
