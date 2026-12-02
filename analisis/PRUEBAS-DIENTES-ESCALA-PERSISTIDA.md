# Pruebas dientes de la escala persistida: diseno y partida

Item 500. `EscalaPersistidaTests` (10 casos) nacio en el item 494 y quedo sin
fila de auditoria en `tools/cobertura-mutacion.ps1`: la cifra de suites con
auditoria estaba en **122 de 123**. Con este informe la suite entra al indice y
la cifra pasa a **123 de 123**. La suite suma una asercion
(`UnDisenioConUnaSolaCifraPropia_CompletaLaOtraDelCatalogo`) porque los dos
respaldos `?? catalog` de `ScaledNumbers.With` no los observaba nadie: la suite
completa pasa de **1008 a 1009** casos.

Método por fila: (1) una edicion de una linea en `src/`; (2) `dotnet build
tests/Ors.Core.Tests/Ors.Core.Tests.csproj -t:Rebuild` y `dotnet test --no-build
--filter "FullyQualifiedName~EscalaPersistidaTests"` (el `-t:Rebuild` es
obligatorio: `Copy-Item` devuelve la fecha vieja al archivo restaurado y MSBuild
saltea la compilacion, con lo que la corrida usa una DLL mutada); (3)
restauracion por copia byte a byte y comparacion de SHA-256 contra el archivo
leido antes de mutar. **27 mutaciones distintas, 42 aplicaciones y 42
restauraciones con SHA-256 identico.**

## Inventario de ramas

`metodo` es el rango del metodo en el archivo de prueba final; `rama` es el
codigo del nucleo que ese metodo mira. Las cifras del catalogo que usan las
pruebas: `engine_hawk` Isp 240 / masa seca 3,5, `engine_kolibri` Isp 260,
`tank_2x4` masa seca 2,0. El preset Realista multiplica el ISP por 1,5, la masa
del motor por 0,5 y la del tanque por 0,25.

| grupo | metodo | lineas (archivo:linea) | rama vigilada |
|---|---|---|---|
| EscalaPersistidaTests | `UnDisenioEscalado_GuardaYReleeLasMismasCifras` | `EscalaPersistidaTests.cs:42-65` | `VesselDesignStore.cs:60` y `:69-70` escritura, `:137` lectura |
| EscalaPersistidaTests | `UnaPartidaEscalada_GuardaYReleeLasMismasCifras` | `EscalaPersistidaTests.cs:67-90` | `SaveGame.cs:650` escritura, `:993` lectura |
| EscalaPersistidaTests | `UnaPartidaEscalada_DeclaraSusCifrasEnElArchivo` | `EscalaPersistidaTests.cs:92-109` | `SaveGame.cs:658-659` los dos campos del JSON |
| EscalaPersistidaTests | `UnDisenioDelCatalogo_NoEscribeCifrasPropias` | `EscalaPersistidaTests.cs:111-120` | `ScaledNumbers.cs:41-44` la igualdad con el catalogo |
| EscalaPersistidaTests | `LasPiezasEscaladasYLasDelCatalogo_ConvivenEnElMismoArchivo` | `EscalaPersistidaTests.cs:122-152` | `SaveGame.cs:650` y `:993` por pieza |
| EscalaPersistidaTests | `UnaNaveDelCatalogo_EnUnMundoRealista_NoCambiaAlRecargar` | `EscalaPersistidaTests.cs:154-177` | `SaveGame.cs:993` no reescala con el mundo |
| EscalaPersistidaTests | `UnDisenioViejo_SinCifrasPropias_SeAbreConLasCifrasDelCatalogo` | `EscalaPersistidaTests.cs:179-205` | `ScaledNumbers.cs:58-61` sin cifras vuelve el catalogo |
| EscalaPersistidaTests | `UnaPartidaVieja_SinCifrasPropias_SeAbreConLasCifrasDelCatalogo` | `EscalaPersistidaTests.cs:207-240` | `SaveGame.cs:993` con los dos campos nulos |
| EscalaPersistidaTests | `UnDisenioConIspPropioInvalido_ProduceErrorClaro` | `EscalaPersistidaTests.cs:242-257` | `ScaledNumbers.cs:86-89`, `VesselDesignStore.cs:130-134` |
| EscalaPersistidaTests | `UnaPartidaConMasaPropiaInvalida_ProduceErrorClaro` | `EscalaPersistidaTests.cs:259-283` | `ScaledNumbers.cs:91-94`, `SaveGame.cs:986-991` |
| EscalaPersistidaTests | `UnDisenioConUnaSolaCifraPropia_CompletaLaOtraDelCatalogo` | `EscalaPersistidaTests.cs:371-399` | `ScaledNumbers.cs:65-66` los dos respaldos `?? catalog` |

## Tabla

`rama` es la rama del nucleo que la prueba mira; `corrida` cita la linea de la
asercion que fallo, con el archivo de prueba final. Las filas 6, 10 y 11 se
re-midieron al cerrar el 513 porque su asercion viva paso a
`UnDisenioConUnaSolaCifraPropia...` (`:371-399`); el resto solo se corrio de
numero y conserva el rojo del 500. El 531 (01/12/2026) re-midio tambien las 17 a
24 sobre el codigo vivo: las ocho siguen mordiendo y lo observado va en
«Correccion del 01/12/2026 (item 531)».

| # | suite | prueba | rama | mutación | corrida | rojo observado | veredicto |
|---|---|---|---|---|---|---|---|
| 1 | EscalaPersistidaTests | EscalaPersistidaTests.UnDisenioEscalado_GuardaYReleeLasMismasCifras | `VesselDesignStore.cs:60` las cifras al capturar | `:60` `ScaledNumbers.Of(part.Definition)` → `(null, null)` | FALLO en `EscalaPersistidaTests.cs:61` | `Assert.Equal Failure: Values are not within 9 decimal places` / `Expected: 360 (rounded from 360)` / `Actual:   240 (rounded from 240)` / `Con error: 1, Superado: 10` | muerde |
| 2 | EscalaPersistidaTests | EscalaPersistidaTests.UnDisenioEscalado_GuardaYReleeLasMismasCifras | `VesselDesignStore.cs:69` el ISP al escribir | `:69` `Isp = isp,` → `Isp = null,` | FALLO en `EscalaPersistidaTests.cs:61` | `Expected: 360 (rounded from 360)` / `Actual:   240 (rounded from 240)` / `Con error: 1, Superado: 10` | muerde |
| 3 | EscalaPersistidaTests | EscalaPersistidaTests.UnDisenioEscalado_GuardaYReleeLasMismasCifras | `VesselDesignStore.cs:70` la masa seca al escribir | `:70` `DryMass = dryMass,` → `DryMass = null,` | FALLO en `EscalaPersistidaTests.cs:62` | `Expected: 1,75 (rounded from 1,75)` / `Actual:   3,5 (rounded from 3,5)` / `Con error: 1, Superado: 10` | muerde |
| 4 | EscalaPersistidaTests | EscalaPersistidaTests.UnDisenioConIspPropioInvalido_ProduceErrorClaro | `VesselDesignStore.cs:131` la guarda del error | `:131` `if (numbersError.Length > 0)` → `if (false)` | FALLO en `EscalaPersistidaTests.cs:253` | `Assert.Throws Failure: No exception was thrown` / `Expected: typeof(Ors.Core.Persistence.DesignException)` / `Con error: 1, Superado: 10` | muerde |
| 5 | EscalaPersistidaTests | EscalaPersistidaTests.UnDisenioConIspPropioInvalido_ProduceErrorClaro | `VesselDesignStore.cs:133` el identificador del mensaje | `:133` se quita `'{saved.DefinitionId}'` del texto | FALLO en `EscalaPersistidaTests.cs:256` | `Assert.Contains Failure: Sub-string not found` / `String:    "La pieza tiene un ISP propio que no es un"···` / `Not found: "engine_hawk"` / `Con error: 1, Superado: 10` | muerde |
| 6 | EscalaPersistidaTests | EscalaPersistidaTests.UnDisenioEscalado_GuardaYReleeLasMismasCifras | `VesselDesignStore.cs:137` las cifras al releer | `:137` `ScaledNumbers.With(definition, saved.Isp, saved.DryMass)` → `definition` | FALLO en `EscalaPersistidaTests.cs:61` | `Expected: 360 (rounded from 360)` / `Actual:   240 (rounded from 240)`; tambien `UnDisenioConUnaSolaCifraPropia...:396` con `Expected: 1,75` / `Actual: 0,5` / `Con error: 2, Superado: 17` | muerde |
| 7 | EscalaPersistidaTests | EscalaPersistidaTests.UnDisenioDelCatalogo_NoEscribeCifrasPropias | `ScaledNumbers.cs:41-44` solo si difiere del catalogo | `:41` `if (catalog.Isp.Equals(...) && catalog.DryMass.Equals(...))` → `if (false)` | FALLO en `EscalaPersistidaTests.cs:118` | `Assert.DoesNotContain Failure: Sub-string found` / `Con error: 1, Superado: 10` | muerde |
| 8 | EscalaPersistidaTests | EscalaPersistidaTests.UnDisenioEscalado_GuardaYReleeLasMismasCifras | `ScaledNumbers.cs:41` la conjuncion de las dos cifras | `:41` `&&` → `\|\|` | FALLO en `EscalaPersistidaTests.cs:63` | `Expected: 0,5 (rounded from 0,5)` / `Actual:   2 (rounded from 2)`; tambien `UnaPartidaEscalada...:88` / `Con error: 2, Superado: 9` | muerde |
| 9 | EscalaPersistidaTests | EscalaPersistidaTests.UnDisenioEscalado_GuardaYReleeLasMismasCifras | `ScaledNumbers.cs:46` el orden de la tupla | `:46` `(definition.Isp, definition.DryMass)` → `(definition.DryMass, definition.Isp)` | FALLO en `EscalaPersistidaTests.cs:61` | `Expected: 360 (rounded from 360)` / `Actual:   1,75 (rounded from 1,75)`; tambien `:107`, `:86` y `:147` / `Con error: 4, Superado: 7` | muerde |
| 10 | EscalaPersistidaTests | EscalaPersistidaTests.UnDisenioConUnaSolaCifraPropia_CompletaLaOtraDelCatalogo | `ScaledNumbers.cs:65` el respaldo del ISP | `:65` `Isp = isp ?? catalog.Isp` → `isp ?? 0.0` | FALLO en `EscalaPersistidaTests.cs:395` | `Expected: 260 (rounded from 260)` / `Actual:   0 (rounded from 0)` / `Con error: 1, Superado: 18` | muerde |
| 11 | EscalaPersistidaTests | EscalaPersistidaTests.UnDisenioConUnaSolaCifraPropia_CompletaLaOtraDelCatalogo | `ScaledNumbers.cs:66` el respaldo de la masa seca | `:66` `DryMass = dryMass ?? catalog.DryMass` → `dryMass ?? 0.0` | FALLO en `EscalaPersistidaTests.cs:398` | `Expected: 3,5 (rounded from 3,5)` / `Actual:   0 (rounded from 0)` / `Con error: 1, Superado: 18` | muerde |
| 12 | EscalaPersistidaTests | EscalaPersistidaTests.UnDisenioConIspPropioInvalido_ProduceErrorClaro | `ScaledNumbers.cs:86` el borde del ISP | `:86` `storedIsp < 0.0` → `storedIsp < -1.0` | FALLO en `EscalaPersistidaTests.cs:253` | `Assert.Throws Failure: No exception was thrown` / `Expected: typeof(Ors.Core.Persistence.DesignException)` / `Con error: 1, Superado: 10` | muerde |
| 13 | EscalaPersistidaTests | EscalaPersistidaTests.UnDisenioConIspPropioInvalido_ProduceErrorClaro | `ScaledNumbers.cs:88` el texto del ISP | `:88` `"tiene un ISP propio que..."` → `"tiene un ISP que..."` | FALLO en `EscalaPersistidaTests.cs:255` | `Assert.Contains Failure: Sub-string not found` / `String:    "La pieza 'engine_hawk' tiene un ISP que n"···` / `Not found: "ISP propio"` / `Con error: 1, Superado: 10` | muerde |
| 14 | EscalaPersistidaTests | EscalaPersistidaTests.UnaPartidaConMasaPropiaInvalida_ProduceErrorClaro | `ScaledNumbers.cs:91` el borde de la masa seca | `:91` `storedMass < 0.0` → `storedMass < -1.0` | FALLO en `EscalaPersistidaTests.cs:278` | `Assert.Throws Failure: No exception was thrown` / `Expected: typeof(Ors.Core.Persistence.SaveGameException)` / `Con error: 1, Superado: 10` | muerde |
| 15 | EscalaPersistidaTests | EscalaPersistidaTests.UnaPartidaConMasaPropiaInvalida_ProduceErrorClaro | `ScaledNumbers.cs:93` el texto de la masa seca | `:93` `"tiene una masa seca propia que..."` → `"tiene una masa seca que..."` | FALLO en `EscalaPersistidaTests.cs:281` | `Assert.Contains Failure: Sub-string not found` / `String:    "La pieza 'tank_2x4' tiene una masa seca q"···` / `Not found: "masa seca propia"` / `Con error: 1, Superado: 10` | muerde |
| 16 | EscalaPersistidaTests | EscalaPersistidaTests.UnDisenioViejo_SinCifrasPropias_SeAbreConLasCifrasDelCatalogo | `ScaledNumbers.cs:58-61` sin cifras vuelve el catalogo intacto | `:58` `return catalog;` → `return catalog with { Isp = 0.0, DryMass = 0.0 };` | FALLO en `EscalaPersistidaTests.cs:202` | `Expected: 240 (rounded from 240)` / `Actual:   0 (rounded from 0)`; tambien `:237`, `:175` y `LasPiezasEscaladas...:151` / `Con error: 4, Superado: 7` | muerde |
| 17 | EscalaPersistidaTests | EscalaPersistidaTests.UnaPartidaEscalada_GuardaYReleeLasMismasCifras | `SaveGame.cs:650` las cifras al capturar | `:650` `ScaledNumbers.Of(part.Definition)` → `(null, null)` | FALLO en `EscalaPersistidaTests.cs:86` | `Expected: 360 (rounded from 360)` / `Actual:   240 (rounded from 240)`; tambien `:107` y `LasPiezasEscaladas...` / `Con error: 3, Superado: 8` | muerde |
| 18 | EscalaPersistidaTests | EscalaPersistidaTests.UnaPartidaEscalada_DeclaraSusCifrasEnElArchivo | `SaveGame.cs:658` el campo Isp del JSON | `:658` `Isp = isp,` → `Isp = null,` | FALLO en `EscalaPersistidaTests.cs:107` | `Assert.Contains Failure: Sub-string not found` / `Not found: ""Isp": 360"`; tambien `:86` / `Con error: 3, Superado: 8` | muerde |
| 19 | EscalaPersistidaTests | EscalaPersistidaTests.UnaPartidaEscalada_DeclaraSusCifrasEnElArchivo | `SaveGame.cs:659` el campo DryMass del JSON | `:659` `DryMass = dryMass,` → `DryMass = null,` | FALLO en `EscalaPersistidaTests.cs:108` | `Not found: ""DryMass": 1.75"`; tambien `:87` / `Con error: 2, Superado: 9` | muerde |
| 20 | EscalaPersistidaTests | EscalaPersistidaTests.UnaPartidaConMasaPropiaInvalida_ProduceErrorClaro | `SaveGame.cs:987` la guarda del error | `:987` `if (numbersError.Length > 0)` → `if (false)` | FALLO en `EscalaPersistidaTests.cs:278` | `Assert.Throws Failure: No exception was thrown` / `Expected: typeof(Ors.Core.Persistence.SaveGameException)` / `Con error: 1, Superado: 10` | muerde |
| 21 | EscalaPersistidaTests | EscalaPersistidaTests.UnaPartidaConMasaPropiaInvalida_ProduceErrorClaro | `SaveGame.cs:990` el identificador del mensaje | `:990` se quita `'{saved.DefinitionId}'` del texto | FALLO en `EscalaPersistidaTests.cs:282` | `Assert.Contains Failure: Sub-string not found` / `String:    "La pieza tiene una masa seca propia que n"···` / `Not found: "tank_2x4"` / `Con error: 1, Superado: 10` | muerde |
| 22 | EscalaPersistidaTests | EscalaPersistidaTests.LasPiezasEscaladasYLasDelCatalogo_ConvivenEnElMismoArchivo | `SaveGame.cs:993` las cifras al releer | `:993` `definition = ScaledNumbers.With(...)` → `definition = definition;` | FALLO en `EscalaPersistidaTests.cs:147` | `Expected: 360 (rounded from 360)` / `Actual:   240 (rounded from 240)`; tambien `UnaPartidaEscalada...:86` / `Con error: 2, Superado: 9` | muerde |
| 23 | EscalaPersistidaTests | EscalaPersistidaTests.UnaNaveDelCatalogo_EnUnMundoRealista_NoCambiaAlRecargar | `SaveGame.cs:993` la carga no reescala con el mundo | `:993` se envuelve en `DifficultyPresets.For(system.Settings.Difficulty).Apply(...)` | FALLO en `EscalaPersistidaTests.cs:175` | `Expected: 240 (rounded from 240)` / `Actual:   360 (rounded from 360)`; tambien `:86` con `540` / `Con error: 2, Superado: 9` | muerde |
| 24 | EscalaPersistidaTests | EscalaPersistidaTests.UnaPartidaVieja_SinCifrasPropias_SeAbreConLasCifrasDelCatalogo | `SaveGame.cs:993` los nulos no se vuelven ceros | `:993` `With(definition, saved.Isp, saved.DryMass)` → `With(definition, saved.Isp ?? 0.0, saved.DryMass ?? 0.0)` | FALLO en `EscalaPersistidaTests.cs:237` | `Expected: 240 (rounded from 240)` / `Actual:   0 (rounded from 0)`; tambien `:175` / `Con error: 3, Superado: 8` | muerde |

## La aserción que cerro el hueco

| # | rama | asercion agregada | por que no caia |
|---|---|---|---|
| 10-11 | `ScaledNumbers.cs:65-66` los dos respaldos `?? catalog` | `EscalaPersistidaTests.cs:371-399` `UnDisenioConUnaSolaCifraPropia_CompletaLaOtraDelCatalogo` | la salida temprana de `:58` devuelve el catalogo cuando faltan las **dos** cifras, asi que con los diez casos del 494 los dos respaldos quedaban verdes (`Con error: 0, Superado: 10`). El unico archivo que los alcanza es uno escrito a mano con una sola cifra: la prueba carga un motor con solo `"DryMass": 1.75` y otro con solo `"Isp": 300` |

## Equivalentes por dominio

Tres mutaciones dejan la suite en verde y no son huecos:

| # | rama | mutación | por qué es equivalente |
|---|---|---|---|
| E1 | `ScaledNumbers.cs:36-39` el catalogo ausente | la rama devuelve `(definition.Isp, definition.DryMass)` en vez de `(null, null)` | una definicion fuera del catalogo no se puede releer: `VesselDesignStore.cs:118` y `SaveGame.cs:973` la rechazan por identificador antes de mirar las cifras, asi que las dos escrituras producen un archivo igual de inutilizable. Verde: `Con error: 0, Superado: 11` |
| E2 | `ScaledNumbers.cs:41` el termino del ISP | se quita `catalog.Isp.Equals(definition.Isp) &&` y queda solo la masa seca | ninguna pieza del catalogo cambia el ISP sin cambiar la masa: todo ISP mayor que cero es un motor y los presets tambien escalan la masa del motor. Verde: `Con error: 0, Superado: 11` |
| E3 | `ScaledNumbers.cs:58` la bifurcacion | `if (isp is null && dryMass is null)` → `if (false)` | sin salida temprana, `catalog with { Isp = isp ?? catalog.Isp,... }` produce una copia con las mismas dos cifras del catalogo. La regla observable es el valor, no la bifurcacion. Verde: `Con error: 0, Superado: 11` |

## Lo que estas pruebas no cubren

- **El cableado del editor y de la partida.** `game/Scripts/Editor.cs:2467`
  llama a `VesselDesignStore.Save` y `game/Scripts/Main.cs:2090` a
  `SaveGameService.Save`. La regla del nucleo esta cubierta; el enlace de esos
  dos botones no, porque vive en `game/`, que esta unidad no toca.
- **El resto del formato.** `SaveGame.cs` guarda por pieza el color, el gas, la
  carga, el cardan y la integridad (`:666-672`); ninguna de esas ramas se muto
  aca: pertenecen a los items que las introdujeron.
- **La convivencia de versiones.** `VesselDesignStore.CurrentVersion` es 2 y
  `SaveGameService.CurrentVersion` es 4 desde el 502 (antes 1 y 3); el piso
  sigue en 1, asi que un plano v1 y una partida v1 a v3 se siguen abriendo
  (`VersionDatosPorPiezaTests.cs:93-127`, `:162-180`). Lo que cambio es que un
  lector anterior ya no descarta `Isp` y `DryMass` en silencio: la compilacion
  de la version vieja rechaza el archivo nuevo (`:57-76`, `:78-91`, `:131-148`,
  `:150-160`).

## Evidencia literal

Linea base antes de tocar nada:

`text
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj
  Correctas! - Con error:     0, Superado:  1008, Omitido:     0, Total:  1008, Duración: 1 s - Ors.Core.Tests.dll (net8.0)
pwsh tools/cobertura-mutacion.ps1
     suites con auditoria: 122 / 123
     suites sin auditoria: 1
     pruebas auditadas: 341 de 1008 (33,8 %)
     filas de hueco: 41  ->  abiertas 0 | cerradas despues 41
  == Suites sin auditoria (1), orden alfabetico
       1. EscalaPersistidaTests (10)
`

Cierre, sin mutaciones y tras `-t:Rebuild`:

`text
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --no-build
  Correctas! - Con error:     0, Superado:  1009, Omitido:     0, Total:  1009, Duración: 2 s - Ors.Core.Tests.dll (net8.0)
pwsh tools/cobertura-mutacion.ps1
  == Informes leidos: 58
     tablas de auditoria: 62
     suites con auditoria: 123 / 123
     suites sin auditoria: 0
     pruebas auditadas: 352 de 1009 (34,9 %)
     veredictos (filas): muerde 518 | diente corto 8 | no muerde 23 | sin clasificar 10
     filas de hueco: 41  ->  abiertas 0 | cerradas despues 41
  == Huecos abiertos (0)
     352 auditadas + 657 en suites auditadas sin auditar + 0 en suites sin auditar = 1009   [OK]
  == Suites sin auditoria (0), orden alfabetico
`

Las tres tablas de este informe que no son de auditoría (inventario, aserción
agregada y equivalentes) quedan en `tablas ignoradas`; no aportan filas no
resueltas. El script sigue informando **13 filas no resueltas** y **36 filas sin
prueba concreta**, todas de informes anteriores (`PRUEBAS-DIENTES-ANILLO.md:44`,
`PRUEBAS-DIENTES-CARRERA.md:103`), ninguna de este archivo.

## `src/` idéntico

`text
src, 103 archivos.cs, SHA-256 agregado antes de la primera mutación: 00DDD0B7EF851223BF04459D8659C3C9AD7456CA72448E0CA11D6C7B11C390F9
src, 103 archivos.cs, SHA-256 agregado al cerrar:                    00DDD0B7EF851223BF04459D8659C3C9AD7456CA72448E0CA11D6C7B11C390F9
Ors.Core.dll antes de la primera mutación:                            EF6BD79CA8754AE8A05E9D9A53F6270946173E4D3CE8B962A11B18AF1E6D8A55
Ors.Core.dll tras -t:Rebuild (y con la suite en 1009):                EF6BD79CA8754AE8A05E9D9A53F6270946173E4D3CE8B962A11B18AF1E6D8A55
`

El agregado es el SHA-256 de la concatenación, en orden de ruta, de los SHA-256
en hexadecimal de cada `.cs` de `src/` (sin `bin/` ni `obj/`). Las 42
restauraciones compararon además el SHA-256 del archivo restaurado contra el
contenido leído antes de mutar: 42 idénticas. La primera corrida verde de los
dos respaldos `?? catalog` se hizo con los diez casos del 494; tras agregar la
aserción, las dos mutaciones se repitieron hasta el rojo (filas 10 y 11).

## Cierre del 513 (citas vivas)

> Nota del 01/12/2026 (item 531): de las citas de `SaveGame.cs` que este cierre
> da por vivas, dos seguian ocho lineas bajas. La correccion y su medicion van
> al final, en «Correccion del 01/12/2026 (item 531)».

Los hashes `00DDD0...` de arriba son el registro del 500. El 513 no volvio a
medir las 21 filas que solo se corrieron de numero; re-midio las 6, 10 y 11,
cuya asercion viva es hoy `EscalaPersistidaTests.cs:371-399`. Cada una se aplico
sobre el codigo vivo, se corrio con `-t:Rebuild` y se restauro byte a byte: los
rojos quedaron en sus filas. `src/` quedo identico:

`text
src, 103 archivos.cs, SHA-256 agregado antes de la primera mutacion del 513: C61455CC6E8BBABEA7A7D730E28AF2E81745D6EBF15F202BFAFDB9DFBAD4EB01
src, 103 archivos.cs, SHA-256 agregado al cerrar el 513:                     C61455CC6E8BBABEA7A7D730E28AF2E81745D6EBF15F202BFAFDB9DFBAD4EB01
`

Indice, sin `-Actualizar`:

`text
   suites con auditoria: 124 / 124
== Huecos abiertos (0)
`

## Correccion del 01/12/2026 (item 531)

Lo de arriba es el registro del 500 y del 513; no se reescribe. Esta pasada
verifico una por una las citas de `SaveGame.cs` contra el archivo vivo y volvio
a medir las ocho filas de mutacion de esa capa. El titulo del cierre del 513
habla de citas vivas y no lo eran para dos de ellas: seguian ocho lineas bajas.
Se re-anclaron:

- `SaveGame.cs:978-983` (fila de inventario de
  `UnaPartidaConMasaPropiaInvalida_ProduceErrorClaro`) pasa a `:986-991`: la
  captura del error, la guarda, el mensaje y sus dos llaves.
- `SaveGame.cs:965` (equivalente E1) pasa a `:973`:
  `PartCatalog.Require(saved.DefinitionId)` es la linea que rechaza una pieza
  fuera del catalogo. `:965` solo rechaza el identificador en blanco, que no es
  el caso que E1 argumenta.

Las ramas de las filas 17 a 24 conservan su sitio: la sentencia que cada fila
nombra es la que hoy vive en la linea citada, asi que el desfase era de numero y
no de codigo. Se re-midieron igual, con `-t:Rebuild` y restauracion byte a byte
(`SHA-256` identico en las ocho), y las ocho volvieron a morder:

- Fila 17, `SaveGame.cs:650`: `FALLO en EscalaPersistidaTests.cs:86`,
  `Expected: 360 (rounded from 360)` / `Actual:   240 (rounded from 240)`;
  tambien `:107` y `:147`. `Con error: 3, Superado: 16`.
- Fila 18, `SaveGame.cs:658`: `FALLO en:107`, `Not found: ""Isp": 360"`;
  tambien `:86` y `:147`. `Con error: 3, Superado: 16`.
- Fila 19, `SaveGame.cs:659`: `FALLO en:108`,
  `Not found: ""DryMass": 1.75"`; tambien `:87` con `Expected: 1,75` /
  `Actual: 3,5`. `Con error: 2, Superado: 17`.
- Fila 20, `SaveGame.cs:987`: `FALLO en:278`, `No exception was thrown`;
  tambien `:324` en las dos teorias de `1e400`. `Con error: 3, Superado: 16`.
- Fila 21, `SaveGame.cs:990`: `FALLO en:282`, `Not found: "tank_2x4"`;
  tambien `:327` en las dos teorias, con `Strings differ`. `Con error: 3,
  Superado: 16`.
- Fila 22, `SaveGame.cs:993`: `FALLO en:147`, `Expected: 360` /
  `Actual: 240`; tambien `:86`. `Con error: 2, Superado: 17`.
- Fila 23, `SaveGame.cs:993`: `FALLO en:175`, `Expected: 240 (rounded from
  240)` / `Actual: 360 (rounded from 360)`; tambien `:86` con `540`.
  `Con error: 2, Superado: 17`.
- Fila 24, `SaveGame.cs:993`: `FALLO en:237`, `Expected: 240` /
  `Actual: 0`; tambien `:175` y `:151` con `Expected: 2` / `Actual: 0`.
  `Con error: 3, Superado: 16`.

El rojo es el que el 500 anoto; lo que difiere es el recuento de superadas: las
filas de la tabla dicen `Superado: 8`, `9` o `10` porque la suite tenia once
casos, y hoy tiene diecinueve (las cuatro teorias suman ocho). Las lineas de
asercion son las mismas: `:86`, `:87`, `:107`, `:108`, `:147`, `:151`, `:175`,
`:237`, `:278`, `:282`. Con estas ocho, las aplicaciones medidas sobre este
archivo pasan de 42 a 50 y las restauraciones identicas de 42 a 50; las
mutaciones distintas siguen siendo 27.

`src/` volvio identico tras cada restauracion y tras el `-t:Rebuild` de cierre:

`text
src, 104 archivos.cs, SHA-256 agregado antes de la primera mutacion del 531: 41E85E74F5E1FFDBE982E471DBFAB7ED2A19344B5C5125401BD847D5F4E618A5
src, 104 archivos.cs, SHA-256 agregado al cerrar el 531:                     41E85E74F5E1FFDBE982E471DBFAB7ED2A19344B5C5125401BD847D5F4E618A5
SaveGame.cs antes y despues de las ocho mutaciones:                          A2F4739AD8A70EF5E36B347E286F2702B373A9B490552F631553216054DE7BD2
`

Suite enfocada tras el cierre: `Con error: 0, Superado: 19, Omitido: 0,
Total: 19`.

Indice, sin `-Actualizar`:

`text
   suites con auditoria: 126 / 126
== Huecos abiertos (0)
`

Las 13 filas no resueltas y las 36 filas sin prueba concreta que el script
informa son las mismas de antes y salen de otros informes
(`PRUEBAS-DIENTES-ANILLO.md:44`, `PRUEBAS-DIENTES-CARRERA.md:103`); esta
correccion no agrega ninguna.

## Key Learnings

- Un respaldo `x ?? catalogo` detrás de una salida temprana de "los dos nulos"
  no lo observa ninguna prueba que solo cargue archivos completos o vacíos: hace
  falta un archivo con **una sola** cifra para alcanzarlo.
- La restauración por `Copy-Item` deja el timestamp viejo y MSBuild saltea la
  compilación: sin `-t:Rebuild` la corrida siguiente mide la DLL mutada y el rojo
  aparece en la prueba equivocada.
- Quitar un término de una conjunción solo es hueco si el término puede cambiar
  por separado en los datos reales; acá todo ISP mayor que cero es un motor cuya
  masa también se escala, así que ese término es equivalente y se documenta.
