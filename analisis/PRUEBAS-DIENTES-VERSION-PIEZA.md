# Pruebas dientes de la version por pieza: diseno y partida

Item 508. `VersionDatosPorPiezaTests` (6 casos) nacio en el item 502 y quedo sin
fila de auditoria en `tools/cobertura-mutacion.ps1`: la cifra de suites con
auditoria estaba en **123 de 124**. Con este informe la suite entra al indice y
la cifra pasa a **124 de 124**. La suite suma un caso
(`UnPlanoDeLaVersion1_SeSigueAbriendoYUnaPosteriorALaDos_SeRechaza`) y dos
aserciones de presencia (`"DryMass"` en la partida y en el plano) porque el rango
real del plano y la escritura de la masa seca no los observaba nadie: la suite
completa pasa de **1015 a 1016** casos.

Metodo por fila: (1) una edicion de una linea en `src/Ors.Core/Persistence/`;
(2) `dotnet build tests/Ors.Core.Tests/Ors.Core.Tests.csproj -t:Rebuild` y
`dotnet test --no-build --filter "FullyQualifiedName~VersionDatosPorPiezaTests"`
(el `-t:Rebuild` es obligatorio: la restauracion devuelve la fecha vieja al
archivo y MSBuild saltea la compilacion, con lo que la corrida siguiente usa una
DLL mutada); (3) restauracion byte a byte y comparacion de SHA-256 contra el
archivo leido antes de mutar. **17 mutaciones distintas de rama (15 de auditoria
y 2 equivalentes), 19 aplicaciones y 19 restauraciones con SHA-256 identico**, mas
una corrida de control que quita las dos aserciones agregadas y deja las dos
masas secas en nulo para mostrar el verde previo.

## Alcance de la medicion

La suite no ejecuta dos compilaciones: el lector de la version anterior esta
modelado dentro de la prueba (`LecturaDeLaVersion3` y `LecturaDelPlanoV1`, con
los esquemas `SaveGameV3` y `VesselDesignV1`) y el archivo real lo escribe esta
compilacion. Por eso las mutaciones de auditoria se aplican al **escritor** y a
los **rangos** del nucleo, que son las ramas que el archivo real recorre; el
descarte de los campos al reguardar lo hace el esquema modelado y se afirma por
construccion, no por mutacion de `src/`.

## Inventario de ramas

`lineas` es el rango del metodo en el archivo de prueba final; `rama` es el
codigo del nucleo que ese metodo mira.

| grupo | metodo | lineas (archivo:linea) | rama vigilada |
|---|---|---|---|
| VersionDatosPorPiezaTests | `UnArchivoV3ConCifrasPorPieza_AlPasarPorElLectorDeLaVersion3_PierdeLasCifras` | `VersionDatosPorPiezaTests.cs:58-76` | `SaveGame.cs:650` captura y `:658-659` escritura de las dos cifras |
| VersionDatosPorPiezaTests | `LaPartidaEscritaPorEstaCompilacion_ElLectorDeLaVersion3LaRechaza` | `VersionDatosPorPiezaTests.cs:79-91` | `SaveGame.cs:624` y `:464` la version que declara la partida |
| VersionDatosPorPiezaTests | `UnaPartidaV3SinCifrasPropias_SigueAbriendoConLasDelCatalogo` | `VersionDatosPorPiezaTests.cs:94-127` | `SaveGame.cs:470` y `:937` el rango, y `:993` los nulos que vuelven del catalogo |
| VersionDatosPorPiezaTests | `UnPlanoV1ConCifrasPropias_AlPasarPorElLectorDeLaVersion1_LasPierde` | `VersionDatosPorPiezaTests.cs:132-148` | `VesselDesignStore.cs:60` captura y `:69-70` escritura de las dos cifras |
| VersionDatosPorPiezaTests | `ElPlanoEscritoPorEstaCompilacion_ElLectorDeLaVersion1LoRechaza` | `VersionDatosPorPiezaTests.cs:151-160` | `VesselDesignStore.cs:51` y `:31` la version que declara el plano |
| VersionDatosPorPiezaTests | `UnPlanoDeLaVersion1_SeSigueAbriendoYUnaPosteriorALaDos_SeRechaza` | `VersionDatosPorPiezaTests.cs:163-186` | `VesselDesignStore.cs:90` el piso y el techo del rango del plano |
| VersionDatosPorPiezaTests | `EstaCompilacion_DeclaraLaVersionNuevaEnLaPartidaYEnElPlano` | `VersionDatosPorPiezaTests.cs:191-200` | `SaveGame.cs:624` y `:464`, `VesselDesignStore.cs:51` y `:31` |

## Tabla

`rama` es la rama del nucleo que la prueba mira; `corrida` cita la linea que
fallo, con el archivo de prueba final (7 casos en la suite).

| # | suite | prueba | rama | mutación | corrida | rojo observado | veredicto |
|---|---|---|---|---|---|---|---|
| 1 | VersionDatosPorPiezaTests | VersionDatosPorPiezaTests.UnArchivoV3ConCifrasPorPieza_AlPasarPorElLectorDeLaVersion3_PierdeLasCifras | `SaveGame.cs:658` el ISP al escribir la pieza | `:658` `Isp = isp,` -> `Isp = null,` | FALLO en `VersionDatosPorPiezaTests.cs:66` | `Assert.Contains Failure: Sub-string not found` / `Not found: ""Isp""` / `Con error: 1, Superado: 6` | muerde |
| 2 | VersionDatosPorPiezaTests | VersionDatosPorPiezaTests.UnArchivoV3ConCifrasPorPieza_AlPasarPorElLectorDeLaVersion3_PierdeLasCifras | `SaveGame.cs:659` la masa seca al escribir la pieza | `:659` `DryMass = dryMass,` -> `DryMass = null,` | FALLO en `VersionDatosPorPiezaTests.cs:67` | `Assert.Contains Failure: Sub-string not found` / `Not found: ""DryMass""` / `Con error: 1, Superado: 6` | muerde |
| 3 | VersionDatosPorPiezaTests | VersionDatosPorPiezaTests.UnArchivoV3ConCifrasPorPieza_AlPasarPorElLectorDeLaVersion3_PierdeLasCifras | `SaveGame.cs:650` las cifras al capturar | `:650` `ScaledNumbers.Of(part.Definition)` -> `(null, null)` | FALLO en `VersionDatosPorPiezaTests.cs:66` | `Assert.Contains Failure: Sub-string not found` / `Not found: ""Isp""` / `Con error: 1, Superado: 6` | muerde |
| 4 | VersionDatosPorPiezaTests | VersionDatosPorPiezaTests.LaPartidaEscritaPorEstaCompilacion_ElLectorDeLaVersion3LaRechaza | `SaveGame.cs:624` la version que escribe la partida | `:624` `Version = CurrentVersion,` -> `Version = 3,` | FALLO en `VersionDatosPorPiezaTests.cs:87` | `Assert.Throws Failure: No exception was thrown` / `Expected: typeof(Ors.Core.Persistence.SaveGameException)` / `Con error: 2, Superado: 5` | muerde |
| 5 | VersionDatosPorPiezaTests | VersionDatosPorPiezaTests.LaPartidaEscritaPorEstaCompilacion_ElLectorDeLaVersion3LaRechaza | `SaveGame.cs:464` la version declarada | `:464` `CurrentVersion = 4` -> `CurrentVersion = 3` | FALLO en `VersionDatosPorPiezaTests.cs:87` | `Assert.Throws Failure: No exception was thrown` / `Expected: typeof(Ors.Core.Persistence.SaveGameException)` / `Con error: 2, Superado: 5` | muerde |
| 6 | VersionDatosPorPiezaTests | VersionDatosPorPiezaTests.UnaPartidaV3SinCifrasPropias_SigueAbriendoConLasDelCatalogo | `SaveGame.cs:470` el piso del rango de la partida | `:470` `FirstSupportedVersion = 1` -> `FirstSupportedVersion = 4` | FALLO en `VersionDatosPorPiezaTests.cs:119` | `Ors.Core.Persistence.SaveGameException: Version de partida 3 no soportada (se aceptan de 4 a 4).` / `Con error: 1, Superado: 6` | muerde |
| 7 | VersionDatosPorPiezaTests | VersionDatosPorPiezaTests.UnaPartidaV3SinCifrasPropias_SigueAbriendoConLasDelCatalogo | `SaveGame.cs:937` el techo del rango de la partida | `:937` `save.Version > CurrentVersion` -> `save.Version > 2` | FALLO en `VersionDatosPorPiezaTests.cs:119` | `Ors.Core.Persistence.SaveGameException: Version de partida 3 no soportada (se aceptan de 1 a 4).` / `Con error: 1, Superado: 6` | muerde |
| 8 | VersionDatosPorPiezaTests | VersionDatosPorPiezaTests.UnaPartidaV3SinCifrasPropias_SigueAbriendoConLasDelCatalogo | `SaveGame.cs:993` los nulos no se vuelven ceros | `:993` `With(definition, saved.Isp, saved.DryMass)` -> `With(definition, saved.Isp ?? 0.0, saved.DryMass ?? 0.0)` | FALLO en `VersionDatosPorPiezaTests.cs:124` | `Assert.Equal Failure: Values are not within 9 decimal places` / `Expected: 240 (rounded from 240)` / `Actual:   0 (rounded from 0)` / `Con error: 1, Superado: 6` | muerde |
| 9 | VersionDatosPorPiezaTests | VersionDatosPorPiezaTests.UnPlanoV1ConCifrasPropias_AlPasarPorElLectorDeLaVersion1_LasPierde | `VesselDesignStore.cs:69` el ISP al escribir la pieza | `:69` `Isp = isp,` -> `Isp = null,` | FALLO en `VersionDatosPorPiezaTests.cs:140` | `Assert.Contains Failure: Sub-string not found` / `Not found: ""Isp""` / `Con error: 1, Superado: 6` | muerde |
| 10 | VersionDatosPorPiezaTests | VersionDatosPorPiezaTests.UnPlanoV1ConCifrasPropias_AlPasarPorElLectorDeLaVersion1_LasPierde | `VesselDesignStore.cs:70` la masa seca al escribir la pieza | `:70` `DryMass = dryMass,` -> `DryMass = null,` | FALLO en `VersionDatosPorPiezaTests.cs:141` | `Assert.Contains Failure: Sub-string not found` / `Not found: ""DryMass""` / `Con error: 1, Superado: 6` | muerde |
| 11 | VersionDatosPorPiezaTests | VersionDatosPorPiezaTests.UnPlanoV1ConCifrasPropias_AlPasarPorElLectorDeLaVersion1_LasPierde | `VesselDesignStore.cs:60` las cifras al capturar | `:60` `ScaledNumbers.Of(part.Definition)` -> `(null, null)` | FALLO en `VersionDatosPorPiezaTests.cs:140` | `Assert.Contains Failure: Sub-string not found` / `Not found: ""Isp""` / `Con error: 1, Superado: 6` | muerde |
| 12 | VersionDatosPorPiezaTests | VersionDatosPorPiezaTests.EstaCompilacion_DeclaraLaVersionNuevaEnLaPartidaYEnElPlano | `SaveGame.cs:624` la partida declara la version nueva | `:624` `Version = CurrentVersion,` -> `Version = 3,` | FALLO en `VersionDatosPorPiezaTests.cs:198` | `Assert.Contains Failure: Sub-string not found` / `Not found: ""Version": 4"` / `Con error: 2, Superado: 5` | muerde |
| 13 | VersionDatosPorPiezaTests | VersionDatosPorPiezaTests.EstaCompilacion_DeclaraLaVersionNuevaEnLaPartidaYEnElPlano | `VesselDesignStore.cs:51` el plano declara la version nueva | `:51` `Version = CurrentVersion,` -> `Version = 1,` | FALLO en `VersionDatosPorPiezaTests.cs:199` | `Assert.Contains Failure: Sub-string not found` / `Not found: ""Version": 2"` / `Con error: 2, Superado: 5` | muerde |
| 14 | VersionDatosPorPiezaTests | VersionDatosPorPiezaTests.EstaCompilacion_DeclaraLaVersionNuevaEnLaPartidaYEnElPlano | `SaveGame.cs:464` la version declarada de la partida | `:464` `CurrentVersion = 4` -> `CurrentVersion = 3` | FALLO en `VersionDatosPorPiezaTests.cs:198` | `Assert.Contains Failure: Sub-string not found` / `Not found: ""Version": 4"` / `Con error: 2, Superado: 5` | muerde |
| 15 | VersionDatosPorPiezaTests | VersionDatosPorPiezaTests.EstaCompilacion_DeclaraLaVersionNuevaEnLaPartidaYEnElPlano | `VesselDesignStore.cs:31` la version declarada del plano | `:31` `CurrentVersion = 2` -> `CurrentVersion = 1` | FALLO en `VersionDatosPorPiezaTests.cs:199` | `Assert.Contains Failure: Sub-string not found` / `Not found: ""Version": 2"` / `Con error: 2, Superado: 5` | muerde |
| 16 | VersionDatosPorPiezaTests | VersionDatosPorPiezaTests.ElPlanoEscritoPorEstaCompilacion_ElLectorDeLaVersion1LoRechaza | `VesselDesignStore.cs:51` el plano no se declara legible por la v1 | `:51` `Version = CurrentVersion,` -> `Version = 1,` | FALLO en `VersionDatosPorPiezaTests.cs:156` | `Assert.Throws Failure: No exception was thrown` / `Expected: typeof(Ors.Core.Persistence.DesignException)` / `Con error: 2, Superado: 5` | muerde |
| 17 | VersionDatosPorPiezaTests | VersionDatosPorPiezaTests.ElPlanoEscritoPorEstaCompilacion_ElLectorDeLaVersion1LoRechaza | `VesselDesignStore.cs:31` la version declarada del plano | `:31` `CurrentVersion = 2` -> `CurrentVersion = 1` | FALLO en `VersionDatosPorPiezaTests.cs:156` | `Assert.Throws Failure: No exception was thrown` / `Expected: typeof(Ors.Core.Persistence.DesignException)` / `Con error: 2, Superado: 5` | muerde |
| 18 | VersionDatosPorPiezaTests | VersionDatosPorPiezaTests.UnPlanoDeLaVersion1_SeSigueAbriendoYUnaPosteriorALaDos_SeRechaza | `VesselDesignStore.cs:90` el piso del rango del plano | `:90` `design.Version < FirstSupportedVersion` -> `design.Version < 2` | FALLO en `VersionDatosPorPiezaTests.cs:177` | `Ors.Core.Persistence.DesignException: Version de disenio 1 no soportada (se aceptan de 1 a 2).` / `Con error: 1, Superado: 6` | muerde |
| 19 | VersionDatosPorPiezaTests | VersionDatosPorPiezaTests.UnPlanoDeLaVersion1_SeSigueAbriendoYUnaPosteriorALaDos_SeRechaza | `VesselDesignStore.cs:90` el techo del rango del plano | `:90` `design.Version > CurrentVersion` -> `design.Version > 3` | FALLO en `VersionDatosPorPiezaTests.cs:181` | `Assert.Throws Failure: No exception was thrown` / `Expected: typeof(Ors.Core.Persistence.DesignException)` / `Con error: 1, Superado: 6` | muerde |

## Las aserciones que cerraron los huecos

| # | rama | asercion agregada | por que no caia |
|---|---|---|---|
| 2, 10 | `SaveGame.cs:659` y `VesselDesignStore.cs:70` la masa seca al escribir | `VersionDatosPorPiezaTests.cs:67` y `:141` `Assert.Contains("\"DryMass\"",...)` | las dos pruebas afirmaban la presencia solo de `"Isp"`. Corrida de control con las dos aserciones quitadas y las dos masas secas en nulo: `Correctas! - Con error: 0, Superado: 7, Omitido: 0, Total: 7`; con las lineas puestas, las filas 2 y 10 caen |
| 18, 19 | `VesselDesignStore.cs:90` el rango real del plano | `VersionDatosPorPiezaTests.cs:163-186` `UnPlanoDeLaVersion1_SeSigueAbriendoYUnaPosteriorALaDos_SeRechaza` | el unico lector de plano de la suite era el modelado (`LecturaDelPlanoV1`), asi que el rango real no lo recorria ninguna prueba: la v1 con cifras se abre por `FromJson` y la v3 se rechaza |

## Equivalentes por dominio

Dos mutaciones dejan la suite en verde y no son huecos:

| # | rama | mutación | por qué es equivalente |
|---|---|---|---|
| E1 | `SaveGame.cs:993` la reconstruccion de la definicion | `ScaledNumbers.With(definition, saved.Isp, saved.DryMass)` -> `definition` | la partida v3 de la fila 6 no trae ninguna de las dos cifras, y `ScaledNumbers.cs:58-61` devuelve el catalogo tal cual cuando las dos son nulas: las dos expresiones producen la misma definicion. Verde: `Con error: 0, Superado: 7` |
| E2 | `VesselDesignStore.cs:137` la reconstruccion de la definicion | `ScaledNumbers.With(definition, saved.Isp, saved.DryMass)` -> `ScaledNumbers.With(definition, null, null)` | el plano v1 del caso 18 tampoco trae cifras y el respaldo `?? catalog` de `ScaledNumbers.cs:65-66` devuelve las del catalogo. Verde: `Con error: 0, Superado: 7` |

## Lo que estas pruebas no cubren

- **Los mensajes de los lectores reales.** `SaveGame.cs:940` y
  `VesselDesignStore.cs:93` no los fija esta suite: los textos que afirma
  (`no soportada`, `4`, `2`) los produce el esquema modelado
  (`VersionDatosPorPiezaTests.cs:266-268` y `:318-319`). El mensaje del plano lo
  fija la prueba de version no soportada de
  `tests/Ors.Core.Tests/VesselDesignTests.cs:139-146`, que queda fuera de esta
  unidad.
- **Las cifras invalidas.** `SaveGame.cs:986-991` y
  `VesselDesignStore.cs:130-134` no tienen caso aca: los cubre
  `EscalaPersistidaTests` (filas 4, 5, 14, 15, 20 y 21 de
  `analisis/PRUEBAS-DIENTES-ESCALA-PERSISTIDA.md`).
- **El resto de los campos por pieza.** `SaveGame.cs:660-673` guarda el color,
  el gas, la carga, el cardan y la integridad; ninguna de esas ramas se muto aca.
- **El cableado del editor y de la partida.** Vive en `game/`, que esta unidad no
  toca (ver `analisis/PRUEBAS-DIENTES-ESCALA-PERSISTIDA.md:92-95`).

## Evidencia literal

Antes de editar la suite (1015 casos en total):

`text
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --filter "FullyQualifiedName~VersionDatosPorPiezaTests"
  Correctas! - Con error:     0, Superado:     6, Omitido:     0, Total:     6, Duración: 157 ms - Ors.Core.Tests.dll (net8.0)
pwsh tools/cobertura-mutacion.ps1
     suites con auditoria: 123 / 124
     suites sin auditoria: 1
     pruebas auditadas: 352 de 1015 (34,7 %)
     filas de hueco: 41  ->  abiertas 0 | cerradas despues 41
  == Suites sin auditoria (1), orden alfabetico
       1. VersionDatosPorPiezaTests (6)
`

Despues de las dos aserciones (1016 casos en total), con las mutaciones
revertidas y tras `-t:Rebuild`:

`text
dotnet build tests/Ors.Core.Tests/Ors.Core.Tests.csproj -t:Rebuild
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --no-build
  Correctas! - Con error:     0, Superado:  1016, Omitido:     0, Total:  1016, Duración: 1 s - Ors.Core.Tests.dll (net8.0)
pwsh tools/cobertura-mutacion.ps1
  == Informes leidos: 59
     tablas de auditoria: 63
     suites con auditoria: 124 / 124
     suites sin auditoria: 0
     pruebas auditadas: 359 de 1016 (35,3 %)
     filas de hueco: 41  ->  abiertas 0 | cerradas despues 41
  == Huecos abiertos (0)
     359 auditadas + 657 en suites auditadas sin auditar + 0 en suites sin auditar = 1016   [OK]
  == Suites sin auditoria (0), orden alfabetico
`

## `src/` identico

`text
src, 103 archivos.cs, SHA-256 agregado antes de la primera mutación: C7557D6B83D12AEA79E14C07F23580D982AFD8E4912E4481E6AED44BA6F613D2
src, 103 archivos.cs, SHA-256 agregado al cerrar:                    C7557D6B83D12AEA79E14C07F23580D982AFD8E4912E4481E6AED44BA6F613D2
SaveGame.cs:                                                          75453053A628B500A64BF1B077E5E32DFEA1FE77F4C8B97121DED9E4944A98D3
VesselDesignStore.cs:                                                 1DE6A22B195270CDC77ED39B9677B0FD18F8AB816C2A121C080D04BA2CB5AD5A
`

El agregado es el SHA-256 de la concatenacion, en orden de ruta, de los SHA-256
en hexadecimal de cada `.cs` de `src/` (sin `bin/` ni `obj/`). Las 19
restauraciones de `src/` y la restauracion triple de la corrida de control
compararon ademas el SHA-256 del archivo restaurado contra el contenido leido
antes de mutar: 20 identicas.

## Key Learnings

- Una prueba que afirma la presencia de **una** cifra no fija la escritura de la
  otra: `"Isp"` en el archivo dejaba verde la masa seca en nulo, y la asercion
  que faltaba era una linea.
- El rango de la partida se vigila por el archivo v3 que se abre; el del plano
  necesita un caso propio, porque el unico lector de plano de la suite era el
  esquema modelado y no recorre `VesselDesignStore.cs:90`.
- `-t:Rebuild` despues de cada restauracion no es opcional: sin el, la corrida
  siguiente mide la DLL mutada y el rojo aparece en la prueba equivocada.
