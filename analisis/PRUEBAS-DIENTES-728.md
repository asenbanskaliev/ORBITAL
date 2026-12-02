# Dientes de 728 — el calculo del instrumento de FPS

Item 728. El instrumento tiene dos mitades y solo una se puede probar en el
nucleo: la **captura** de tiempos entre cuadros vive en `game/Scripts/SelfTest.Fps.cs`
y necesita una ventana real; el **calculo** —media, peor cuadro, percentil y
guardas de ventana— vive en `src/Ors.Core/Telemetry/FrameTimeCounter.cs` y se
prueba con intervalos conocidos en
`tests/Ors.Core.Tests/ContadorDeCuadrosTests.cs`. Esta tabla muta el calculo,
que es lo unico que una corrida de `dotnet test` puede matar; el humo de ventana
se declara aparte y no es una medicion.

## Tabla de dientes

| # | unidad | archivo | prueba (`[Fact]` literal) | mutación | rojo observado | restitución | veredicto |
|---|---|---|---|---|---|---|---|
| 1 | 728 | `src/Ors.Core/Telemetry/FrameTimeCounter.cs` | `ContadorDeCuadrosTests.ElCalentamientoDeclarado_NoEntraEnLaCuenta` | `:98` el descarte del calentamiento cambia de `_elapsedSeconds <= _warmupSeconds` a `<`; el intervalo que cruza el limite entra a la ventana | `Con error Ors.Core.Tests.ContadorDeCuadrosTests.ElCalentamientoDeclarado_NoEntraEnLaCuenta` / `Assert.Equal Failure: Values differ` / `Expected: 100` / `Actual:   101` / `Con error: 1, Superado: 5, Omitido: 0, Total: 6` | se repone `<=` y el SHA-256 de `FrameTimeCounter.cs` vuelve a `674497B3CC867A7C96343E60E85A470A770A1896705B0CA827B3D0678BB3352E`, el de la corrida verde | muerde |
| 2 | 728 | `src/Ors.Core/Telemetry/FrameTimeCounter.cs` | `ContadorDeCuadrosTests.ElPercentilPedido_EsElQueSeInforma` y `ContadorDeCuadrosTests.CienCuadrosConocidos_DanLaMediaElPeorCuadroYElP99` | `:155` el percentil toma `sorted[0]` en vez de `sorted[rank - 1]`: siempre informa el cuadro mas rapido | `Con error Ors.Core.Tests.ContadorDeCuadrosTests.ElPercentilPedido_EsElQueSeInforma` / `Expected: 50 (rounded from 50)` / `Actual:   100 (rounded from 100)` y, en la misma corrida, `CienCuadrosConocidos_DanLaMediaElPeorCuadroYElP99` con el mismo par / `Con error: 2, Superado: 4, Omitido: 0, Total: 6` | se repone `sorted[rank - 1]` y el SHA-256 vuelve al mismo `674497B3...352E` | muerde |

Dos de dos muerden. La mutación 2 cae en dos pruebas porque la serie documentada
tiene la media, el peor cuadro y el p99 en la misma linea: el p99 equivocado
mueve el numero que las dos leen. La prueba del p95 sigue verde en esa mutación
(`Superado: 4`) porque su valor esperado tambien es el cuadro rapido, y eso es
correcto: el p95 de esa serie no cambia.

## Lo que estas pruebas no pueden morder

- **Que la captura mida cuadros dibujados.** El calculo recibe intervalos; que
  el bucle de `SelfTest.Fps.cs` reciba uno por cuadro de la ventana es una
  propiedad de la escena y se comprueba con el humo, no con xunit.
- **Que el motor honre `VSyncMode.Disabled`.** La linea publica
  `vsync_solicitado=disabled` y el modo anterior; el efectivo depende del driver
  y de `gl_compatibility`, y se deduce de la tasa observada, no de una prueba.
- **Que un FPS alto sea rendimiento bueno.** El instrumento mide una ventana de
  la escena de vuelo por defecto; el escenario, las repeticiones y el veredicto
  son del item 729.

## Evidencia literal

RED de partida: la prueba se escribio antes del contador y no compilaba.

`text
dotnet test <repo>-worktrees\ors-instrumento-fps\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~ContadorDeCuadrosTests"
<repo>-worktrees\ors-instrumento-fps\tests\Ors.Core.Tests\ContadorDeCuadrosTests.cs(150,20): error CS0246: El nombre del tipo o del espacio de nombres 'FrameTimeCounter' no se encontró (¿falta una directiva using o una referencia de ensamblado?) [<repo>-worktrees\ors-instrumento-fps\tests\Ors.Core.Tests\Ors.Core.Tests.csproj]
`

GREEN del calculo, arbol restituido (2026-12-02):

`text
dotnet test <repo>-worktrees\ors-instrumento-fps\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~ContadorDeCuadrosTests"
Correctas! - Con error:     0, Superado:     6, Omitido:     0, Total:     6, Duración: 14 ms - Ors.Core.Tests.dll (net8.0)
`

ROJO de la mutación 1 (`<=` a `<` en `:98`):

`text
dotnet test <repo>-worktrees\ors-instrumento-fps\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~ContadorDeCuadrosTests"
Con error Ors.Core.Tests.ContadorDeCuadrosTests.ElCalentamientoDeclarado_NoEntraEnLaCuenta [1 ms]
Mensaje de error:
Assert.Equal Failure: Values differ
Expected: 100
Actual:   101
Con error! - Con error:     1, Superado:     5, Omitido:     0, Total:     6, Duración: 23 ms - Ors.Core.Tests.dll (net8.0)
`

ROJO de la mutación 2 (`sorted[0]` en `:155`):

`text
dotnet test <repo>-worktrees\ors-instrumento-fps\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~ContadorDeCuadrosTests"
Con error Ors.Core.Tests.ContadorDeCuadrosTests.ElPercentilPedido_EsElQueSeInforma [5 ms]
Mensaje de error:
Expected: 50 (rounded from 50)
Actual:   100 (rounded from 100)
Con error Ors.Core.Tests.ContadorDeCuadrosTests.CienCuadrosConocidos_DanLaMediaElPeorCuadroYElP99 [< 1 ms]
Mensaje de error:
Expected: 50 (rounded from 50)
Actual:   100 (rounded from 100)
Con error! - Con error:     2, Superado:     4, Omitido:     0, Total:     6, Duración: 14 ms - Ors.Core.Tests.dll (net8.0)
`

Restitución por hash, calculo y prueba intactos:

`text
FrameTimeCounter.cs = 674497B3CC867A7C96343E60E85A470A770A1896705B0CA827B3D0678BB3352E
ContadorDeCuadrosTests.cs = 8312CF58A298D70ED8DD53EE9103D3BA02C38BEA3BCCBD6225137A8F715C1660
`

Suite completa, seis pruebas mas que antes de esta unidad:

`text
dotnet test <repo>-worktrees\ors-instrumento-fps\tests\Ors.Core.Tests\Ors.Core.Tests.csproj
Correctas! - Con error:     0, Superado:  1286, Omitido:     0, Total:  1286, Duración: 5 s - Ors.Core.Tests.dll (net8.0)
`

Puerta completa en verde (28 escenas, ninguna bandera nueva en `verify.ps1`):

`text
pwsh -NoProfile -File <repo>-worktrees\ors-instrumento-fps\tools\verify.ps1
  mixedtest: 35 secciones prometidas y todas impresas
  readme: 28 verificaciones de escena, coincide con las escenas
[verde] verificacion COMPLETA en verde: build, suite y 28 verificaciones de escena.
`

## Humo de ventana (declarado humo, no medicion)

Dos corridas de humo sobre `res://Scenes/Main.tscn`, ninguna de ellas una
medicion: la primera imprimio la linea y comparo la huella de los archivos del
jugador antes y despues (identica); la segunda repitio el mismo comando solo
para leer el `stderr` completo, porque el scratch de la primera ya se habia
borrado. En las dos: `APPDATA` propio borrado al cerrar, `Get-Process Godot*`
vacio antes y despues. **La cifra no es un resultado de rendimiento: solo prueba
que la linea se imprime, que la ventana esta declarada y que el sincronismo se
quito** (una tasa muy por encima de la pantalla no existe con vsync activo). El
escenario, las repeticiones y el veredicto contra los 60 FPS son del item 729.

`text
FPSTEST fps_medios=217.205 fps_minimo=81.646 fps_p99=145.455 percentil=99 ventana_s=10.004 cuadros=2173 ventana_objetivo_s=10.000 calentamiento_s=2.000 pantalla=1280x720 vsync_antes=enabled vsync_solicitado=disabled ok=True
`

stderr de la corrida con ventana, completo:

`text
WARNING: 2 ObjectDB instances were leaked at exit (run with `--verbose` for details).
   at: cleanup (core/object/object.cpp:2536)
`

Guarda sin ventana, la misma escena con `--headless` (codigo de salida 2, sin
numero inventado y `stderr` vacio):

`text
FPSTEST NO_MEDIDO motivo="sin ventana: DisplayServer=headless" ventana_objetivo_s=10.000 calentamiento_s=2.000 percentil=99 cuadros=0 ventana_s=0.000
`

## Recuento

| veredicto | mutaciones | filas |
|---|---:|---:|
| detectadas (al menos un rojo observado) | 2 | 2 |
| supervivientes | 0 | 0 |
| inválidas (no compilan o rompen el arnés) | 0 | 0 |
| **total** | **2** | **2** |

## Key Learnings

- El descarte del calentamiento tiene que incluir el intervalo que cruza el
  limite: con `<` en vez de `<=` entra un cuadro de medio segundo y el "peor
  cuadro" pasa a ser un artefacto del arranque, no del juego.
- El percentil se calcula sobre tiempos de cuadro y no sobre FPS: el p99 de los
  tiempos es el piso de la tasa, y tomarlo del extremo equivocado del arreglo
  informa siempre el cuadro mas rapido, que es el unico numero que no sirve.
- La guarda de ventana vacia devuelve tasas en cero y un motivo, no ceros
  disfrazados de medicion; un solo cuadro no es una distribucion y la prueba lo
  exige aunque el piso de tiempo se haya cumplido.
