# Dientes de `RailDriftTests`

Ítem 309. La suite de rieles quedó sin mutación observada en el ítem 300: el
índice la contaba como una de las suites sin auditoría. Tiene **una** prueba y
**cuatro aserciones**. Se aplicó una mutación mínima por aserción, en
`src/Ors.Core/`, compilada y corrida con `--filter` sobre la suite cada vez.
**Muerden las cuatro.** Ninguna prueba fue modificada: no hizo falta una
aserción nueva.

El hallazgo de la unidad no es una aserción muda: es que las dos aserciones
numéricas no tienen el mismo margen. La de **posición es más estricta** que la
de **tiempo**, así que hay un desplazamiento que la primera atrapa y la segunda
deja pasar. Detalle en «Las que no muerden».

Ninguna corrida ejecutó la suite completa: sólo `dotnet build` sobre
`tests/Ors.Core.Tests/Ors.Core.Tests.csproj` y el `--filter` indicado. El
`--list-tests` final sigue dando **702** pruebas.

## Tabla

| # | suite | prueba | mutación (archivo:línea) | corrida | veredicto |
|---|---|---|---|---|---|
| 1 | `RailDriftTests` | `UnTramoDeUnMillonDeSegundosEnRieles_NoAcumulaDeriva` | `Physics/TimeWarpController.cs:81` `Clamp(index, 0, MaxIndex)` → `Clamp(index, 0, MaxPhysicsIndex)` | FALLÓ en `RailDriftTests.cs:60`: `Expected: False` / `Actual:   True` | muerde |
| 2 | `RailDriftTests` | `UnTramoDeUnMillonDeSegundosEnRieles_NoAcumulaDeriva` | `Physics/FlightSimulator.cs:347` `Mode = FlightMode.OnRails` → `FlightMode.Physics` | FALLÓ en `RailDriftTests.cs:77`: `Expected: OnRails` / `Actual:   Physics` | muerde |
| 3 | `RailDriftTests` | `UnTramoDeUnMillonDeSegundosEnRieles_NoAcumulaDeriva` | `Physics/FlightSimulator.cs:316` `simulated` → `× (1.0 + 1e-6)` (desplaza 1 s en el tramo) | FALLÓ en `RailDriftTests.cs:78`: `el tiempo simulado se corrio 1,000E+000 s en 24000 fotogramas (tolerancia 1,0E-005 s)` | muerde |
| 4 | `RailDriftTests` | `UnTramoDeUnMillonDeSegundosEnRieles_NoAcumulaDeriva` | `Orbital/ConicOrbit.cs:227` anomalía verdadera → `System.Math.Round(..., 3)` | FALLÓ en `RailDriftTests.cs:82`: `la nave derivo 8,195E+001 m en 10^6 s de rieles (tolerancia 1,000E-002 m)` | muerde |
| 5 | `RailDriftTests` | `UnTramoDeUnMillonDeSegundosEnRieles_NoAcumulaDeriva` | `Physics/FlightSimulator.cs:1206` `StateAt(target)` → `StateAt(Time)` (reloj exacto, propagación congelada) | FALLÓ en `RailDriftTests.cs:82`: `la nave derivo 5,237E+004 m en 10^6 s de rieles (tolerancia 1,000E-002 m)` | muerde |
| 6 | `RailDriftTests` | `UnTramoDeUnMillonDeSegundosEnRieles_NoAcumulaDeriva` | `Physics/FlightSimulator.cs:316` `simulated` → `× (1.0 + 9e-12)` (desplaza 9,0e-6 s: por debajo del techo de tiempo) | FALLÓ sólo en `RailDriftTests.cs:82`: `la nave derivo 1,197E-002 m …`; la aserción de tiempo quedó en verde | muerde |

La fila 5 es la que separa las dos magnitudes: la propagación se rompe y el
reloj queda exacto, de modo que el rojo de `:82` no puede venir del tiempo. La
fila 6 es la que ordena los márgenes: el desplazamiento es de 9,0e-6 s, o sea
por debajo de `TimeTolerance = 1e-5`, y aun así la posición falla.

## Las que no muerden

Ninguna de las cuatro aserciones quedó muda. Pero **no todas aportan el mismo
diente**:

- `RailDriftTests.cs:78` (tiempo, techo `1e-5` s) y `RailDriftTests.cs:82`
  (posición, techo `1e-2` m) miden la misma magnitud: sobre rieles la nave no se
  integra, se propaga desde la cónica congelada, así que la posición es
  `P(Time)` y su única fuente de error es el reloj. La posición no es
  redundante, pero está **más apretada**: el orbe usado da
  `v = sqrt(mu / r) = sqrt(9,8 · 314970² / 614970) = 1257,3 m/s`, de modo que
  1 cm equivale a `7,95e-6` s y 1e-5 s equivale a `1,26e-2` m.
- Consecuencia medida: **la aserción de tiempo nunca puede fallar sola**. Un
  desplazamiento mayor que `1e-5` s ya produce 1,26 cm y viola la de posición.
  Se la observó fallar (fila 3) porque se evalúa antes, no porque discrimine
  algo propio. Su margen es 1,26 veces más flojo que el de la de posición.
- La de posición **sí** falla sola (fila 6) y además cubre lo que el reloj no ve
  (filas 4 y 5). Es la aserción que aporta el diente de la prueba.

No hay doble medición del mismo error en un sentido dañino: la prueba declara
las dos magnitudes y la más estricta es la observable. Queda anotado porque
quien ajuste `TimeTolerance` hacia arriba no gana nada, y quien la ajuste hacia
abajo hasta `7,9e-6` no cambia el comportamiento de la suite.

## Comentario desfasado en la prueba

`RailDriftTests.cs:20-25` explica las tolerancias con la geometría de la Tierra
real: «un centímetro sobre 6,7 millones de metros de radio son 1,5e-9 rad» y
«la deriva es de 3,45e-7 s y 4,34e-4 m». La prueba no usa esa Tierra: usa la del
sistema por defecto, radio `314.970 m`, con la órbita a `614.970 m`. Ahí 1 cm
son `1,6e-8 rad`, once veces más de lo que dice el comentario. Las cifras de
deriva son del mismo orden que las observadas —la corrida de la fila 6 deja ver
que el sesgo base es `≈2,1e-7` s— pero la geometría citada pertenece a otro
cuerpo. No se tocó: es un comentario, no una aserción, y el número correcto sale
de la medición de esta unidad.

## Evidencia

El filtro de cada corrida fue `--filter "FullyQualifiedName~RailDriftTests"`.

`text
línea base, antes de mutar:
dotnet test … --filter "FullyQualifiedName~RailDriftTests"
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 848 ms

# 1  TimeWarpController.cs:81  Clamp(…, MaxIndex) → MaxPhysicsIndex
  Con error Ors.Core.Tests.RailDriftTests.UnTramoDeUnMillonDeSegundosEnRieles_NoAcumulaDeriva [21 ms]
  Mensaje de error:
   Assert.False Failure
Expected: False
Actual:   True
  Seguimiento de la pila:
     at Ors.Core.Tests.RailDriftTests.UnTramoDeUnMillonDeSegundosEnRieles_NoAcumulaDeriva in …\RailDriftTests.cs:line 60
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1

# 2  FlightSimulator.cs:347  Mode = FlightMode.OnRails → Physics
  Con error Ors.Core.Tests.RailDriftTests.UnTramoDeUnMillonDeSegundosEnRieles_NoAcumulaDeriva [871 ms]
  Mensaje de error:
   Assert.Equal Failure: Values differ
Expected: OnRails
Actual:   Physics
  Seguimiento de la pila:
     at Ors.Core.Tests.RailDriftTests.UnTramoDeUnMillonDeSegundosEnRieles_NoAcumulaDeriva in …\RailDriftTests.cs:line 77
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1

# 3  FlightSimulator.cs:316  simulated × (1 + 1e-6)
  Con error Ors.Core.Tests.RailDriftTests.UnTramoDeUnMillonDeSegundosEnRieles_NoAcumulaDeriva [1 s]
  Mensaje de error:
   el tiempo simulado se corrio 1,000E+000 s en 24000 fotogramas (tolerancia 1,0E-005 s)
  Seguimiento de la pila:
     at Ors.Core.Tests.RailDriftTests.UnTramoDeUnMillonDeSegundosEnRieles_NoAcumulaDeriva in …\RailDriftTests.cs:line 78
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1

# 4  ConicOrbit.cs:227  anomalía verdadera → Round(…, 3)
  Con error Ors.Core.Tests.RailDriftTests.UnTramoDeUnMillonDeSegundosEnRieles_NoAcumulaDeriva [909 ms]
  Mensaje de error:
   la nave derivo 8,195E+001 m en 10^6 s de rieles (tolerancia 1,000E-002 m)
  Seguimiento de la pila:
     at Ors.Core.Tests.RailDriftTests.UnTramoDeUnMillonDeSegundosEnRieles_NoAcumulaDeriva in …\RailDriftTests.cs:line 82
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1

# 5  FlightSimulator.cs:1206  StateAt(target) → StateAt(Time)
  Con error Ors.Core.Tests.RailDriftTests.UnTramoDeUnMillonDeSegundosEnRieles_NoAcumulaDeriva [1 s]
  Mensaje de error:
   la nave derivo 5,237E+004 m en 10^6 s de rieles (tolerancia 1,000E-002 m)
  Seguimiento de la pila:
     at Ors.Core.Tests.RailDriftTests.UnTramoDeUnMillonDeSegundosEnRieles_NoAcumulaDeriva in …\RailDriftTests.cs:line 82
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1

# 6  FlightSimulator.cs:316  simulated × (1 + 9e-12)   ← tiempo en verde, posición en rojo
  Con error Ors.Core.Tests.RailDriftTests.UnTramoDeUnMillonDeSegundosEnRieles_NoAcumulaDeriva [833 ms]
  Mensaje de error:
   la nave derivo 1,197E-002 m en 10^6 s de rieles (tolerancia 1,000E-002 m)
  Seguimiento de la pila:
     at Ors.Core.Tests.RailDriftTests.UnTramoDeUnMillonDeSegundosEnRieles_NoAcumulaDeriva in …\RailDriftTests.cs:line 82
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1

# control de la ventana: × (1 + 5e-12), 5,1e-6 s
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 1 s

# control del techo de tiempo: × (1 + 1e-11), 1,021e-5 s
  Mensaje de error:
   el tiempo simulado se corrio 1,021E-005 s en 24000 fotogramas (tolerancia 1,0E-005 s)
     at …\RailDriftTests.cs:line 78

# todas restauradas y recompiladas
dotnet build tests/Ors.Core.Tests/Ors.Core.Tests.csproj
  antes de recompilar:  18:53:15.183   (Ors.Core.dll)
  después de recompilar: 18:53:45.353  (Ors.Core.dll)
dotnet test … --filter "FullyQualifiedName~RailDriftTests"
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 1 s
dotnet test … --list-tests  -> 702 pruebas
`

Los dos controles calibran la ventana sin tocar la prueba: `5,1e-6` s pasa las
cuatro; `1,021e-5` s ya rompe el techo de tiempo. La posición rompe en
`7,95e-6` s, entre los dos.

## `src/` idéntico

`text
src, 91 archivos fuente, SHA-256 agregado antes:   5E8596D27DB54A23575341495ABF43125FB459D3FAE5166F26959CF60496ACE3
src, 91 archivos fuente, SHA-256 agregado después: 5E8596D27DB54A23575341495ABF43125FB459D3FAE5166F26959CF60496ACE3
`

El `dotnet build` deja `.cs` generados bajo `src/Ors.Core/obj/Debug/net8.0`
(`AssemblyAttributes`, `AssemblyInfo`, `GlobalUsings`); son salida de
compilación y quedan fuera del agregado. El agregado es SHA-256 de la lista
ordenada de `ruta + hash` de los 91 `.cs` fuente, sin `bin/` ni `obj/`.

## Key Learnings

- Las cuatro aserciones muerden, pero la de posición es la más estricta: 1 cm a
  1257,3 m/s son `7,95e-6` s, así que el techo de `1e-5` s de la de tiempo es
  1,26 veces más flojo y nunca falla sola.
- Un desplazamiento de `9e-6` s deja el reloj dentro de tolerancia y la posición
  fuera: la ventana existe y se midió, de modo que la tolerancia de posición no
  repite la de tiempo, la aprieta.
- El comentario de la prueba mide con la Tierra real (6,7e6 m) y no con la del
  sistema por defecto (614.970 m de radio orbital): el radian por centímetro que
  cita está once veces por debajo del cierto.
