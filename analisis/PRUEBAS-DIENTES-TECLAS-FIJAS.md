# Pruebas dientes de las teclas fijas: diseno y partida

Item 515. `FixedKeysTests` (4 casos) nacio en el item 511 y quedo sin fila de
auditoria en `tools/cobertura-mutacion.ps1`: la cifra de suites con auditoria
estaba en **124 de 125**. Con este informe la suite entra al indice y la cifra
pasa a **125 de 125**. La suite suma **dos aserciones** (la lista real entera y
la cadena de tres roles) y **ningun caso**: sigue con 4 casos y la suite
completa sigue en **1032**.

Método por fila: (1) una edicion en `src/Ors.Core/Settings/KeyBindings.cs`;
(2) `dotnet build Ors.slnx -t:Rebuild` y `dotnet test
tests/Ors.Core.Tests/Ors.Core.Tests.csproj --no-build --filter
"FullyQualifiedName~FixedKeysTests"`; (3) restauracion por copia byte a byte y
comparacion de SHA-256 contra el archivo leido antes de mutar. **19 mutaciones
distintas, 19 aplicaciones y 19 restauraciones con SHA-256 identico.**

**Se descarto una primera tanda de seis corridas.** Se lanzaron con la ruta del
proyecto de pruebas relativa, y el proceso compilo y probo `<repo>` en vez de
este worktree: la DLL del worktree quedo en el hash de linea base
(`3ACA3140B4F7`) en las seis y todo dio verde. El control que lo delata es el
hash de la DLL de salida antes de cada corrida, que queda abajo. Con la ruta
absoluta, `-t:Rebuild` sobre el csproj de pruebas si reconstruye `Ors.Core`
(`3ACA3140B4F7` → `BA51F5C73D7C`), y las corridas de evidencia se hicieron con el
build de la solucion.

## Inventario de ramas

`metodo` es el rango del metodo en el archivo de prueba final; `rama` es el
codigo del nucleo que ese metodo mira.

| grupo | metodo | lineas (archivo:linea) | rama vigilada |
|---|---|---|---|
| FixedKeysTests | `LasTeclasFijas_NoSeRepiten` | `FixedKeysTests.cs:21-48` | `KeyBindings.cs:213` la lista real en `Problems`, `:160-165` la derivacion de `All` (filtro, orden, tecla), `:198-207` el rechazo de la repeticion |
| FixedKeysTests | `UnaTeclaRepetida_NombraElRolQueLaPierde` | `FixedKeysTests.cs:51-79` | `KeyBindings.cs:188` la materializacion, `:200` la deteccion, `:202` el texto, `:203` el `continue`, `:206` el dueno |
| FixedKeysTests | `UnaListaVacia_EsUnProblema` | `FixedKeysTests.cs:82-90` | `KeyBindings.cs:190` la guarda del vacio, `:192` el texto |
| FixedKeysTests | `LasTeclasFijas_QuedanReservadas` | `FixedKeysTests.cs:93-102` | `KeyBindings.cs:240` las fijas dentro de `Reserved`, `:252` el rechazo |

## Tabla

`rama` es la rama del nucleo que la prueba mira; `corrida` cita la linea de la
aserción que fallo, con el archivo de prueba final (4 casos en la suite).

| # | suite | prueba | rama | mutación | corrida | rojo observado | veredicto |
|---|---|---|---|---|---|---|---|
| 1 | FixedKeysTests | FixedKeysTests.LasTeclasFijas_NoSeRepiten | `KeyBindings.cs:213` la lista real | `:213` `Problems(All)` → `Problems(Array.Empty<(string Role, string Key)>)` | FALLO en `FixedKeysTests.cs:26` | `Assert.Empty Failure: Collection was not empty` / `Collection: ["Fixed: la lista de teclas fijas esta vacia"]` / `Con error: 1, Superado: 3` | muerde |
| 2 | FixedKeysTests | FixedKeysTests.LasTeclasFijas_NoSeRepiten | `KeyBindings.cs:129` la constante `Map` y `:198-207` el bucle de duenos | `:129` `Map = "M"` → `Map = "P"` | FALLO en `FixedKeysTests.cs:26` | `Assert.Empty Failure: Collection was not empty` / `Collection: ["Map: la tecla P ya la usa Ascent"]` / `Con error: 1, Superado: 3` | muerde |
| 3 | FixedKeysTests | FixedKeysTests.LasTeclasFijas_NoSeRepiten | `KeyBindings.cs:162` el filtro de `All` | `:162` se agrega `&& field.Name != nameof(SurfaceJump)` | FALLO en `FixedKeysTests.cs:27` | `Assert.Equal Failure: Values differ` / `Expected: 6` / `Actual:   5` / `Con error: 1, Superado: 3` | muerde |
| 4 | FixedKeysTests | FixedKeysTests.LasTeclasFijas_NoSeRepiten | `KeyBindings.cs:163` el orden de `All` | `:163` `OrderBy(field => field.MetadataToken)` → `OrderByDescending(field => field.MetadataToken)` | FALLO en `FixedKeysTests.cs:37` | `Assert.Equal Failure: Collections differ` / `↓ (pos 0)` / `Expected: [Tuple ("Ascent", "P"), Tuple ("Map", "M"), Tuple ("SystemView", "V"), Tuple ("Audio", "F2"), Tuple ("OrbitJump", "F6"), ···]` / `Actual:   [Tuple ("SurfaceJump", "F7"), Tuple ("OrbitJump", "F6"), Tuple ("Audio", "F2"), Tuple ("SystemView", "V"), Tuple ("Map", "M"), ···]` / `Con error: 1, Superado: 3` | muerde |
| 5 | FixedKeysTests | FixedKeysTests.LasTeclasFijas_NoSeRepiten | `KeyBindings.cs:164` la tecla de cada rol | `:164` `(field.Name, (string)field.GetRawConstantValue!)` → `(field.Name, field.Name)` | FALLO en `FixedKeysTests.cs:37` | `Assert.Equal Failure: Collections differ` / `↓ (pos 0)` / `Actual: [Tuple ("Ascent", "Ascent"), Tuple ("Map", "Map"), Tuple ("SystemView", "SystemView"), Tuple ("Audio", "Audio"), Tuple ("OrbitJump", "OrbitJump"), ···]` / `Con error: 1, Superado: 3` | muerde |
| 6 | FixedKeysTests | FixedKeysTests.LasTeclasFijas_NoSeRepiten | `FixedKeysTests.cs:28-30` la cuenta distinta, con `KeyBindings.cs:200` ciego | doble: `:129` `Map = "P"` y `:200` `if (owners.TryGetValue(...))` → `... && false` | FALLO en `FixedKeysTests.cs:28` y en `UnaTeclaRepetida...:62` | `Assert.Equal Failure: Values differ` / `Expected: 6` / `Actual:   5` / `Assert.Empty` de `:26` queda verde / `Con error: 2, Superado: 2` | muerde |
| 7 | FixedKeysTests | FixedKeysTests.UnaTeclaRepetida_NombraElRolQueLaPierde | `KeyBindings.cs:188` la materializacion | `:188` `entries.ToList` → `entries.Skip(1).ToList` | FALLO en `FixedKeysTests.cs:62` | `Assert.Equal Failure: Collections differ` / `↓ (pos 0)` / `Expected: string[] ["Audio: la tecla P ya la usa Ascent"]` / `Actual:   List<string> []` / `Con error: 1, Superado: 3` | muerde |
| 8 | FixedKeysTests | FixedKeysTests.UnaTeclaRepetida_NombraElRolQueLaPierde | `KeyBindings.cs:200` la deteccion del dueno | `:200` `if (owners.TryGetValue(key, out string? first))` → `... && false` | FALLO en `FixedKeysTests.cs:62` | `Assert.Equal Failure: Collections differ` / `↓ (pos 0)` / `Expected: string[] ["Audio: la tecla P ya la usa Ascent"]` / `Actual:   List<string> []` / `Con error: 1, Superado: 3` | muerde |
| 9 | FixedKeysTests | FixedKeysTests.UnaTeclaRepetida_NombraElRolQueLaPierde | `KeyBindings.cs:202` el texto del aviso | `:202` `$"{role}: la tecla {key} ya la usa {first}"` → `$"{first}: la tecla {key} ya la usa {role}"` | FALLO en `FixedKeysTests.cs:62` | `Actual: List<string> ["Ascent: la tecla P ya la usa Audio"]` / `↑ (pos 0)` / `Con error: 1, Superado: 3` | muerde |
| 10 | FixedKeysTests | FixedKeysTests.UnaTeclaRepetida_NombraElRolQueLaPierde | `KeyBindings.cs:206` el registro del dueno | `:206` `owners[key] = role` → `owners[key] = "Nadie"` | FALLO en `FixedKeysTests.cs:62` | `Actual: List<string> ["Audio: la tecla P ya la usa Nadie"]` / `↑ (pos 0)` / `Con error: 1, Superado: 3` | muerde |
| 11 | FixedKeysTests | FixedKeysTests.UnaTeclaRepetida_NombraElRolQueLaPierde | `KeyBindings.cs:203` el `continue` que fija el dueno | se quita `:203` `continue;` | FALLO en `FixedKeysTests.cs:67` | `Assert.Equal Failure: Collections differ` / `↓ (pos 1)` / `Expected: string[] ["Audio: la tecla P ya la usa Ascent", "Map: la tecla P ya la usa Ascent"]` / `Actual: List<string> ["Audio: la tecla P ya la usa Ascent", "Map: la tecla P ya la usa Audio"]` / `Con error: 1, Superado: 3` | muerde |
| 12 | FixedKeysTests | FixedKeysTests.UnaListaVacia_EsUnProblema | `KeyBindings.cs:190` la guarda del vacio | `:190` `if (list.Count == 0)` → `if (false)` | FALLO en `FixedKeysTests.cs:89` | `Assert.Equal Failure: Collections differ` / `↓ (pos 0)` / `Expected: string[] ["Fixed: la lista de teclas fijas esta vacia"]` / `Actual:   List<string> []` / `Con error: 1, Superado: 3` | muerde |
| 13 | FixedKeysTests | FixedKeysTests.UnaListaVacia_EsUnProblema | `KeyBindings.cs:192` el texto del vacio | `:192` `"Fixed: la lista de teclas fijas esta vacia"` → `"Fixed: la lista esta vacia"` | FALLO en `FixedKeysTests.cs:89` | `Expected: ["Fixed: la lista de teclas fijas esta vacia"]` / `Actual:   ["Fixed: la lista esta vacia"]` / `↑ (pos 0)` / `Con error: 1, Superado: 3` | muerde |
| 14 | FixedKeysTests | FixedKeysTests.LasTeclasFijas_QuedanReservadas | `KeyBindings.cs:240` las fijas dentro de `Reserved` | `:240` `Fixed.All.Select(entry => entry.Key)` → `.Select(entry => entry.Role)` | FALLO en `FixedKeysTests.cs:100` | `Ascent: P` / `Con error: 1, Superado: 3` | muerde |
| 15 | FixedKeysTests | FixedKeysTests.LasTeclasFijas_QuedanReservadas | `KeyBindings.cs:252` el rechazo por `Reserved` | `:252` `=> Reserved.Contains(key)` → `=> !Reserved.Contains(key)` | FALLO en `FixedKeysTests.cs:100` | `Ascent: P` / `Con error: 1, Superado: 3` | muerde |

## Las dos aserciones que cerraron los huecos

| # | rama | aserción agregada | por qué no caía |
|---|---|---|---|
| 4-5 | `KeyBindings.cs:163` el orden y `:164` el par rol/tecla | `FixedKeysTests.cs:37-47` la lista real entera, en el orden de declaracion | `Reserved` se arma con las teclas de `All` (`:240`) y la prueba 4 compara contra ese mismo conjunto: invertir el par o reordenar la lista deja las dos de acuerdo. Las tres aserciones originales contaban y comparaban distincion, no valores, asi que las dos mutaciones daban `Con error: 0, Superado: 4` |
| 11 | `KeyBindings.cs:203` el `continue` | `FixedKeysTests.cs:67-78` tres roles sobre la misma tecla | con dos roles el `continue` no se alcanza: la lista del 511 tenia un solo repetido, y quitar la linea daba `Con error: 0, Superado: 4`. El tercer rol es el unico que puede ver quien conserva la tecla |

## Equivalentes por dominio

Tres mutaciones dejan la suite en verde y no son huecos:

| # | rama | mutación | verde observado | por qué es equivalente |
|---|---|---|---|---|
| E1 | `KeyBindings.cs:249` el comparador de `Reserved` | `StringComparer.Ordinal` → `OrdinalIgnoreCase` | `Con error: 0, Superado: 4` | los nombres de tecla son los del enum `Key` (`"P"`, `"F2"`, `"Shift"`), siempre en su caja exacta: ningun valor que produzcan `Key.ToString` ni la tabla de fabrica cambia con el comparador. La caja exacta del conjunto la fija `KeyBindingsTests.cs:258-268` con la lista literal |
| E2 | `KeyBindings.cs:162` el filtro de tipo de `All` | se quita `&& field.FieldType == typeof(string)` | `Con error: 0, Superado: 4` | `typeof(Fixed)` no tiene otro campo publico estatico: la reflexion sobre la DLL da seis, los seis `String` (`PUB Ascent: String` hasta `PUB SurfaceJump: String`), y el respaldo de `All` es privado (`PRIV <All>k__BackingField: IReadOnlyList`1`) |
| E3 | `KeyBindings.cs:196` el comparador de los duenos | `StringComparer.Ordinal` → `OrdinalIgnoreCase` | `Con error: 0, Superado: 4` | misma razon que E1: dos nombres que solo difieran en la caja no salen de `Key.ToString`, y el mapa rechaza por nombre exacto |

## Ramas que esta suite no mira

| # | rama | mutación | quien la mira |
|---|---|---|---|
| N1 | `KeyBindings.cs:241-248` las nueve teclas continuas y `"Shift"` dentro de `Reserved` | se quita `"Shift",` del `Concat` | esta suite queda verde (`Con error: 0, Superado: 4`) porque solo recorre `Fixed.All` (`FixedKeysTests.cs:98`); caen seis casos de `KeyBindingsTests`, entre ellos `LasTeclasReservadas_SonLasFijasYLasDelMovimientoContinuo` en `KeyBindingsTests.cs:266` (`Con error: 6, Superado: 51`) |

## Lo que estas pruebas no cubren

- **El conjunto completo de `Reserved`.** Las nueve teclas del movimiento
  continuo y `Shift` no salen de `Fixed.All`; el conjunto lo fija
  `KeyBindingsTests.cs:250-269` con la lista literal.
- **El despacho de la escena.** `game/Scripts/Main.cs` resuelve el rol de cada
  tecla contra estas constantes (`FixedKeyRole`); la prueba de la franja y del
  despacho vive en la escena del 511, y esta unidad no toca `game/`.
- **El orden como orden visible.** La asercion nueva fija el orden de
  declaracion, que es el que publica la franja del HUD; el enlace con la franja
  vive en `game/`.

## Evidencia literal

Control de la DLL mutada: SHA-256 (12 primeros digitos) de
`tests/Ors.Core.Tests/bin/Debug/net8.0/Ors.Core.dll` en cada corrida, tras
`dotnet build Ors.slnx -t:Rebuild`.

`text
linea base                                          3ACA3140B4F7
fila  1  BA51F5C73D7C    fila  2  007E7140B016    fila  3  9B14ADBCAE68
fila  4  2B50D46DD3F3    fila  5  A407DA29E691    fila  6  09D3BFFB0AC2
fila  7  C255791EA9D6    fila  8  15E53ABF7F7A    fila  9  0BCC39B904D3
fila 10  331485C7D561    fila 11  4853C7302870    fila 12  C41504EFEC96
fila 13  0237BB597F71    fila 14  B200393FA7CD    fila 15  5AC44E2EB1D1
E1 74DDECD79A00   E2 4DD0530BD80D   E3 1C2BFB667D74   N1 057A3F3B186D
`

Linea base antes de tocar nada y cierre, sin mutaciones:

`text
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj
  Correctas! - Con error:     0, Superado:  1032, Omitido:     0, Total:  1032, Duración: 3 s - Ors.Core.Tests.dll (net8.0)
pwsh tools/cobertura-mutacion.ps1   (antes)
     suites con auditoria: 124 / 125
     suites sin auditoria: 1
     pruebas auditadas: 359 de 1032 (34,8 %)
      1. FixedKeysTests (4)
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --no-build
  Correctas! - Con error:     0, Superado:  1032, Omitido:     0, Total:  1032, Duración: 1 s - Ors.Core.Tests.dll (net8.0)
pwsh tools/cobertura-mutacion.ps1   (al cerrar)
== Informes leidos: 60
   tablas de auditoria: 64
   tablas ignoradas (no son de auditoria): 38
   suites con auditoria: 125 / 125
   suites sin auditoria: 0
   pruebas auditadas: 363 de 1032 (35,2 %)
   veredictos (filas): muerde 552 | diente corto 8 | no muerde 23 | sin clasificar 10
   filas de hueco: 41  ->  abiertas 0 | cerradas despues 41
   abiertas por veredicto: diente corto 0 | no muerde 0 | sin clasificar 0
== Huecos abiertos (0)
   363 auditadas + 669 en suites auditadas sin auditar + 0 en suites sin auditar = 1032   [OK]
== Suites sin auditoria (0), orden alfabetico
`

Las cuatro tablas de este informe que no son de auditoria (inventario, asercion
agregada, equivalentes y ramas que mira otra suite) quedan en `tablas
ignoradas`. El script sigue informando **13 filas no resueltas** y **36 filas
sin prueba concreta**, todas de informes anteriores
(`PRUEBAS-DIENTES-ANILLO.md:44`, `PRUEBAS-DIENTES-CARRERA.md:103`), ninguna de
este archivo.

## `src/` idéntico

`text
src, 103 archivos.cs, SHA-256 agregado antes de la primera mutación: E8655D5E32800142CA95AB9F10BF5C3C294F229505C0BEB7931E68604D88413F
src, 103 archivos.cs, SHA-256 agregado al cerrar:                     E8655D5E32800142CA95AB9F10BF5C3C294F229505C0BEB7931E68604D88413F
Ors.Core.dll antes de la primera mutación:                            3ACA3140B4F7F949B9524F5722DE5A90F817D86DBC1EE2C68609573A548A38FD
Ors.Core.dll tras -t:Rebuild (y con la suite en 1032):                3ACA3140B4F7F949B9524F5722DE5A90F817D86DBC1EE2C68609573A548A38FD
KeyBindings.cs antes y despues:                                       66CB1811471B3605CD01FB0359D40ECADD24EFEC3238041D45273F00B680F6DB
`

El agregado es el SHA-256 de la concatenacion, en orden de ruta, de los SHA-256
en hexadecimal de cada `.cs` de `src/` (sin `bin/` ni `obj/`). Las 19
restauraciones compararon ademas el SHA-256 del archivo restaurado contra el
contenido leido antes de mutar: 19 identicas.

## Key Learnings

- Una ruta de proyecto relativa resuelve contra el directorio de trabajo del
  proceso, no contra el worktree: seis corridas compilaron y probaron la otra
  copia del repositorio y dieron verde. El hash de la DLL de salida antes de
  cada corrida es el control que lo delata, y no cuesta nada.
- Una prueba que compara un conjunto derivado contra la estructura de la que se
  deriva es una tautologia: `Reserved` se arma con `All`, asi que invertir el
  par rol/tecla deja las dos de acuerdo. Hay que fijar el valor, no la relacion.
- Un `continue` que evita reasignar el dueno solo es observable con tres roles
  sobre la misma tecla; con dos, la rama no se alcanza y la prueba parece
  completa.
