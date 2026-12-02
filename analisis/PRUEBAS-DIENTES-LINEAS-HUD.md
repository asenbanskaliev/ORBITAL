# Dientes de `LineasDelHudEnNavesDeFabricaTests`

Ítem 276. La última suite del runner sin mutación observada: seis pruebas. Una
mutación mínima por regla, en `src/Ors.Core/`, compilada y corrida con
`--filter` sobre una sola prueba cada vez. **Muerden las seis.** Ninguna prueba
se modificó: no hizo falta una aserción nueva.

Ninguna corrida ejecutó la suite completa: sólo `dotnet build` sobre
`tests/Ors.Core.Tests/Ors.Core.Tests.csproj` y el `--filter` indicado. El
`--list-tests` final sigue dando **689** pruebas.

## Regla que afirma cada prueba

| # | suite | prueba | nave | regla y pieza que dispara la línea | tabla afirmada |
|---|---|---|---|---|---|
| 1 | `LineasDelHudEnNavesDeFabricaTests` | `NaveDeLaPartidaRapida_TieneLasAletasQueDisparanLaLinea` | `Demostracion` | `Aletas:` = `Attached && ControlSurfaceRules.IsControlSurface` → dos `fin_small` de `SampleVessel.AddFins` | 2 |
| 2 | `LineasDelHudEnNavesDeFabricaTests` | `NaveDeLaPartidaRapida_NoLlevaParacaidasNiTorre` | `Demostracion` | `Paracaidas:` = `HasParachute`, `Torre:` = `AbortRules.IsEscapeSystem` | 0 y 0 |
| 3 | `LineasDelHudEnNavesDeFabricaTests` | `NaveDeReferencia_NoLlevaNingunaDeLasTresPiezas` | `Bietapa` | las tres reglas, sobre la pila sin `AddFins` | 0, 0 y 0 |
| 4 | `LineasDelHudEnNavesDeFabricaTests` | `QuitarLasAletas_DejaLaNaveSinLaPiezaQueDisparaLaLinea` | `Demostracion` | la derivación mira la nave: `Vessel.RemovePart` apaga `Aletas:` | 2 → 0 |
| 5 | `LineasDelHudEnNavesDeFabricaTests` | `NaveDeServicio_NoLlevaParacaidasNiTorreNiAletas` | `Nave de servicio` | las tres reglas sobre `ExampleVessels.BuildServiceShip` | 0, 0 y 0 |
| 6 | `LineasDelHudEnNavesDeFabricaTests` | `CargaPesada_LlevaElParacaidasYLaTorreQueDisparanLasLineas` | `Carga pesada` | `parachute_2x1` + `escape_tower_1x2` de `ExampleVessels.BuildHeavyLift`; ninguna aleta | 1, 1 y 0 |

## Tabla de mutaciones

| # | prueba | mutación (archivo:línea) | corrida | veredicto |
|---|---|---|---|---|
| 1 | `NaveDeLaPartidaRapida_TieneLasAletasQueDisparanLaLinea` | `Parts/SampleVessel.cs:56` `AddFins(vessel);` borrado de `Demo` | FALLÓ en `LineasDelHudEnNavesDeFabricaTests.cs:94` (vía `AfirmarLinea`,:217): `"Aletas:": la nave "Demostracion" lleva 0 pieza(s) … declara 2 (ninguna pieza)` | muerde |
| 2 | `NaveDeLaPartidaRapida_NoLlevaParacaidasNiTorre` | `Parts/PartDefinition.cs:136` `HasParachute => ParachuteArea > 0` → `=> true` | FALLÓ en `…Tests.cs:114`: `"Paracaidas:": la nave "Demostracion" lleva 10 pieza(s) … declara 0` | muerde |
| 2b | `NaveDeLaPartidaRapida_NoLlevaParacaidasNiTorre` | `Parts/AbortRules.cs:160-161` `IsEscapeSystem` → `return true;` | FALLÓ en `…Tests.cs:115`: `"Torre:": la nave "Demostracion" lleva 10 pieza(s) … declara 0` | muerde |
| 3 | `NaveDeReferencia_NoLlevaNingunaDeLasTresPiezas` | `Parts/SampleVessel.cs:76` `AddFins(vessel);` agregado dentro de `AddStack` (la aleta entra por la pila común) | FALLÓ en `…Tests.cs:132`: `"Aletas:": la nave "Bietapa" lleva 2 pieza(s) … declara 0` | muerde |
| 4 | `QuitarLasAletas_DejaLaNaveSinLaPiezaQueDisparaLaLinea` | `Parts/Vessel.cs:428` `RemovePart` devuelve `false` aunque la pieza se quite | FALLÓ en `…Tests.cs:150`: `no se pudo quitar la pieza 8 de Demostracion` | muerde |
| 4b | `QuitarLasAletas_DejaLaNaveSinLaPiezaQueDisparaLaLinea` | `Parts/Vessel.cs:425` `_parts.Remove(part);` borrado: `RemovePart` devuelve `true` sin quitar | FALLÓ en `…Tests.cs:155`: `Assert.Empty Failure: Collection was not empty` / `Collection: [fin_small#8@(-1,-3), fin_small#9@(2,-3)]` | muerde |
| 5 | `NaveDeServicio_NoLlevaParacaidasNiTorreNiAletas` | `Parts/ExampleVessels.cs:88` `fin_small` agregada a `BuildServiceShip` | FALLÓ en `…Tests.cs:175`: `"Aletas:": la nave "Nave de servicio" lleva 1 pieza(s) … declara 0 (1 pieza(s): fin_small)` | muerde |
| 5b | `NaveDeServicio_NoLlevaParacaidasNiTorreNiAletas` | `Parts/ExampleVessels.cs:88` `parachute_2x1` agregada a `BuildServiceShip` | FALLÓ en `…Tests.cs:173`: `"Paracaidas:": la nave "Nave de servicio" lleva 1 pieza(s) … declara 0 (1 pieza(s): parachute_2x1)` | muerde |
| 6 | `CargaPesada_LlevaElParacaidasYLaTorreQueDisparanLasLineas` | `Parts/ExampleVessels.cs:126` `parachute_2x1` borrada de `BuildHeavyLift` | FALLÓ en `…Tests.cs:197`: `"Paracaidas:": la nave "Carga pesada" lleva 0 pieza(s) … declara 1` | muerde |
| 6b | `CargaPesada_LlevaElParacaidasYLaTorreQueDisparanLasLineas` | `Parts/ExampleVessels.cs:127` `escape_tower_1x2` borrada de `BuildHeavyLift` | FALLÓ en `…Tests.cs:198`: `"Torre:": la nave "Carga pesada" lleva 0 pieza(s) … declara 1` | muerde |
| 6c | `CargaPesada_LlevaElParacaidasYLaTorreQueDisparanLasLineas` | `Parts/ExampleVessels.cs:132` `fin_small` agregada a `BuildHeavyLift` | FALLÓ en `…Tests.cs:207`: `"Aletas:": la nave "Carga pesada" lleva 1 pieza(s) … declara 0 (1 pieza(s): fin_small)` | muerde |

Las filas `2b`, `4b`, `5b`, `6b` y `6c` son las otras mitades de las pruebas 2,
4, 5 y 6: cada línea del HUD y cada extremo de la tabla se observa por separado.

## Pruebas que no muerden

Ninguna. No se agregó ninguna aserción a
`tests/Ors.Core.Tests/LineasDelHudEnNavesDeFabricaTests.cs`; el archivo quedó
sin cambios.

Dos aserciones quedan como límite declarado, no como diente faltante:

- Las guardas de id (`…Tests.cs:98` con `fin_small`, `:202` con
  `parachute_2x1` y `:203` con `escape_tower_1x2`) exigen que el recuento se
  mantenga igual y sólo cambie la pieza. El catálogo tiene una sola pieza por
  regla, así que ninguna mutación de un solo punto las alcanza: toda mutación
  mueve primero el recuento, que ya está cubierto.
- `Assert.DoesNotContain` de `…Tests.cs:156` es inalcanzable como rojo propio:
  `Assert.Empty` de la línea 155 cae antes con la misma mutación (`4b`).

## Evidencia

El filtro de cada corrida fue
`--filter "FullyQualifiedName~LineasDelHudEnNavesDeFabricaTests.<prueba>"`,
abreviado abajo como `…~`.

`text
línea base, antes de mutar:
dotnet test … --filter "FullyQualifiedName~LineasDelHudEnNavesDeFabricaTests"
  Correctas! - Con error:     0, Superado:     6, Omitido:     0, Total:     6, Duración: 100 ms - Ors.Core.Tests.dll (net8.0)

# 1  SampleVessel.cs:56  AddFins borrado de Demo
  Con error Ors.Core.Tests.LineasDelHudEnNavesDeFabricaTests.NaveDeLaPartidaRapida_TieneLasAletasQueDisparanLaLinea [9 ms]
  Mensaje de error:
   "Aletas:": la nave "Demostracion" lleva 0 pieza(s) que disparan la linea y la tabla de analisis/HUD-INALCANZABLE.md declara 2 (ninguna pieza)
  Seguimiento de la pila:
     at Ors.Core.Tests.LineasDelHudEnNavesDeFabricaTests.AfirmarLinea(Vessel nave, String linea, Int32 esperadas, List`1 piezas) in …\LineasDelHudEnNavesDeFabricaTests.cs:line 217
   at Ors.Core.Tests.LineasDelHudEnNavesDeFabricaTests.NaveDeLaPartidaRapida_TieneLasAletasQueDisparanLaLinea in …\LineasDelHudEnNavesDeFabricaTests.cs:line 94
  Mensajes de salida estándar:
 "Demostracion": ninguna pieza que disparan "Aletas:"
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 9 ms - Ors.Core.Tests.dll (net8.0)

# 2  PartDefinition.cs:136  HasParachute => true
  Con error Ors.Core.Tests.LineasDelHudEnNavesDeFabricaTests.NaveDeLaPartidaRapida_NoLlevaParacaidasNiTorre [8 ms]
  Mensaje de error:
   "Paracaidas:": la nave "Demostracion" lleva 10 pieza(s) que disparan la linea y la tabla de analisis/HUD-INALCANZABLE.md declara 0 (10 pieza(s): engine_hawk, tank_2x4, tank_2x4, decoupler_2x1, engine_kolibri, tank_2x4, capsule_small, fin_small, fin_small, docking_port_1x1)
  Seguimiento de la pila:
     at Ors.Core.Tests.LineasDelHudEnNavesDeFabricaTests.AfirmarLinea(Vessel nave, String linea, Int32 esperadas, List`1 piezas) in …\LineasDelHudEnNavesDeFabricaTests.cs:line 217
   at Ors.Core.Tests.LineasDelHudEnNavesDeFabricaTests.NaveDeLaPartidaRapida_NoLlevaParacaidasNiTorre in …\LineasDelHudEnNavesDeFabricaTests.cs:line 114
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 8 ms - Ors.Core.Tests.dll (net8.0)

# 2b  AbortRules.cs:160-161  IsEscapeSystem => true
  Con error Ors.Core.Tests.LineasDelHudEnNavesDeFabricaTests.NaveDeLaPartidaRapida_NoLlevaParacaidasNiTorre [8 ms]
  Mensaje de error:
   "Torre:": la nave "Demostracion" lleva 10 pieza(s) que disparan la linea y la tabla de analisis/HUD-INALCANZABLE.md declara 0 (10 pieza(s): engine_hawk, tank_2x4, tank_2x4, decoupler_2x1, engine_kolibri, tank_2x4, capsule_small, fin_small, fin_small, docking_port_1x1)
   at Ors.Core.Tests.LineasDelHudEnNavesDeFabricaTests.NaveDeLaPartidaRapida_NoLlevaParacaidasNiTorre in …\LineasDelHudEnNavesDeFabricaTests.cs:line 115
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 8 ms - Ors.Core.Tests.dll (net8.0)

# 3  SampleVessel.cs:76  AddFins dentro de AddStack
  Con error Ors.Core.Tests.LineasDelHudEnNavesDeFabricaTests.NaveDeReferencia_NoLlevaNingunaDeLasTresPiezas [10 ms]
  Mensaje de error:
   "Aletas:": la nave "Bietapa" lleva 2 pieza(s) que disparan la linea y la tabla de analisis/HUD-INALCANZABLE.md declara 0 (2 pieza(s): fin_small, fin_small)
   at Ors.Core.Tests.LineasDelHudEnNavesDeFabricaTests.NaveDeReferencia_NoLlevaNingunaDeLasTresPiezas in …\LineasDelHudEnNavesDeFabricaTests.cs:line 132
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 10 ms - Ors.Core.Tests.dll (net8.0)

# 4  Vessel.cs:428  RemovePart => false
  Con error Ors.Core.Tests.LineasDelHudEnNavesDeFabricaTests.QuitarLasAletas_DejaLaNaveSinLaPiezaQueDisparaLaLinea [19 ms]
  Mensaje de error:
   no se pudo quitar la pieza 8 de Demostracion
   at Ors.Core.Tests.LineasDelHudEnNavesDeFabricaTests.QuitarLasAletas_DejaLaNaveSinLaPiezaQueDisparaLaLinea in …\LineasDelHudEnNavesDeFabricaTests.cs:line 150
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 19 ms - Ors.Core.Tests.dll (net8.0)

# 4b  Vessel.cs:425  _parts.Remove(part) borrado, RemovePart => true
  Con error Ors.Core.Tests.LineasDelHudEnNavesDeFabricaTests.QuitarLasAletas_DejaLaNaveSinLaPiezaQueDisparaLaLinea [13 ms]
  Mensaje de error:
   Assert.Empty Failure: Collection was not empty
Collection: [fin_small#8@(-1,-3), fin_small#9@(2,-3)]
   at Ors.Core.Tests.LineasDelHudEnNavesDeFabricaTests.QuitarLasAletas_DejaLaNaveSinLaPiezaQueDisparaLaLinea in …\LineasDelHudEnNavesDeFabricaTests.cs:line 155
  Mensajes de salida estándar:
 "Demostracion" sin aletas: 2 pieza(s): fin_small, fin_small
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 13 ms - Ors.Core.Tests.dll (net8.0)

# 5  ExampleVessels.cs:88  fin_small en BuildServiceShip
  Con error Ors.Core.Tests.LineasDelHudEnNavesDeFabricaTests.NaveDeServicio_NoLlevaParacaidasNiTorreNiAletas [7 ms]
  Mensaje de error:
   "Aletas:": la nave "Nave de servicio" lleva 1 pieza(s) que disparan la linea y la tabla de analisis/HUD-INALCANZABLE.md declara 0 (1 pieza(s): fin_small)
   at Ors.Core.Tests.LineasDelHudEnNavesDeFabricaTests.NaveDeServicio_NoLlevaParacaidasNiTorreNiAletas in …\LineasDelHudEnNavesDeFabricaTests.cs:line 175
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 7 ms - Ors.Core.Tests.dll (net8.0)

# 5b  ExampleVessels.cs:88  parachute_2x1 en BuildServiceShip
  Con error Ors.Core.Tests.LineasDelHudEnNavesDeFabricaTests.NaveDeServicio_NoLlevaParacaidasNiTorreNiAletas [12 ms]
  Mensaje de error:
   "Paracaidas:": la nave "Nave de servicio" lleva 1 pieza(s) que disparan la linea y la tabla de analisis/HUD-INALCANZABLE.md declara 0 (1 pieza(s): parachute_2x1)
   at Ors.Core.Tests.LineasDelHudEnNavesDeFabricaTests.NaveDeServicio_NoLlevaParacaidasNiTorreNiAletas in …\LineasDelHudEnNavesDeFabricaTests.cs:line 173
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 12 ms - Ors.Core.Tests.dll (net8.0)

# 6  ExampleVessels.cs:126  parachute_2x1 borrada de BuildHeavyLift
  Mensaje de error:
   "Paracaidas:": la nave "Carga pesada" lleva 0 pieza(s) que disparan la linea y la tabla de analisis/HUD-INALCANZABLE.md declara 1 (ninguna pieza)
   at Ors.Core.Tests.LineasDelHudEnNavesDeFabricaTests.CargaPesada_LlevaElParacaidasYLaTorreQueDisparanLasLineas in …\LineasDelHudEnNavesDeFabricaTests.cs:line 197
  Mensajes de salida estándar:
 "Carga pesada": ninguna pieza que disparan "Paracaidas:" y 1 pieza(s): escape_tower_1x2 que disparan "Torre:"
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 9 ms - Ors.Core.Tests.dll (net8.0)

# 6b  ExampleVessels.cs:127  escape_tower_1x2 borrada de BuildHeavyLift
  Mensaje de error:
   "Torre:": la nave "Carga pesada" lleva 0 pieza(s) que disparan la linea y la tabla de analisis/HUD-INALCANZABLE.md declara 1 (ninguna pieza)
   at Ors.Core.Tests.LineasDelHudEnNavesDeFabricaTests.CargaPesada_LlevaElParacaidasYLaTorreQueDisparanLasLineas in …\LineasDelHudEnNavesDeFabricaTests.cs:line 198
  Mensajes de salida estándar:
 "Carga pesada": 1 pieza(s): parachute_2x1 que disparan "Paracaidas:" y ninguna pieza que disparan "Torre:"
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 9 ms - Ors.Core.Tests.dll (net8.0)

# 6c  ExampleVessels.cs:132  fin_small en BuildHeavyLift
  Mensaje de error:
   "Aletas:": la nave "Carga pesada" lleva 1 pieza(s) que disparan la linea y la tabla de analisis/HUD-INALCANZABLE.md declara 0 (1 pieza(s): fin_small)
   at Ors.Core.Tests.LineasDelHudEnNavesDeFabricaTests.CargaPesada_LlevaElParacaidasYLaTorreQueDisparanLasLineas in …\LineasDelHudEnNavesDeFabricaTests.cs:line 207
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 14 ms - Ors.Core.Tests.dll (net8.0)

# todas restauradas y recompiladas
dotnet build tests/Ors.Core.Tests/Ors.Core.Tests.csproj
  Compilación correcta.
      0 Advertencia(s)
      0 Errores
dotnet test … --no-build --filter "FullyQualifiedName~LineasDelHudEnNavesDeFabricaTests"
  Correctas! - Con error:     0, Superado:     6, Omitido:     0, Total:     6, Duración: 20 ms - Ors.Core.Tests.dll (net8.0)
dotnet test … --no-build --list-tests  -> 689 pruebas
`

## `src/` idéntico

`text
src, 91 archivos fuente, SHA-256 agregado antes:   6EEE66075848A43D596E57CE4060BD4E69087849CA7D2963782D50CC30AA2B24
src, 91 archivos fuente, SHA-256 agregado después: 6EEE66075848A43D596E57CE4060BD4E69087849CA7D2963782D50CC30AA2B24
`

El `dotnet build` dejó los `.cs` generados bajo `src/Ors.Core/obj/Debug/net8.0`
fuera del agregado: la cuenta es de los 91 `.cs` fuente, sin `obj/` ni `bin/`.
El agregado es SHA-256 de la lista ordenada de `ruta + hash` de esos 91
archivos.

## Key Learnings

- La suite ya tenía dientes: las seis pruebas muerden con una mutación de un
  solo punto, y cada mitad de la tabla (`Paracaidas:`, `Torre:`, `Aletas:`) se
  observa por separado porque cada línea tiene su propia regla de núcleo.
- Las dos únicas aserciones sin rojo propio son guardas de id que exigen el
  mismo recuento con otra pieza, y el catálogo tiene una sola pieza por regla:
  no es un hueco de la prueba sino un límite alcanzable sólo agregando piezas.
- Correr la suite con `--no-build` después de revertir habría dado verde sobre
  el binario mutado: recompilar es parte de la reversión, no un extra.
