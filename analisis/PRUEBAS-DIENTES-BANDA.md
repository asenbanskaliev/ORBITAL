# Dientes de `BandaParabolicaTests`

Ítem 312. Tres pruebas sin mutación observada: el índice marcaba **95 / 97**.
Siete mutaciones mínimas en `src/Ors.Core/Orbital/ConicOrbit.cs`, compiladas y
corridas con `--filter` sobre una sola prueba cada vez. **Muerden las tres**, pero
una de ellas con un diente de dos órdenes de magnitud y ninguna cubre el ancho
útil de la banda ni una órbita cerrada.

Ninguna corrida ejecutó la suite completa: sólo `dotnet build` sobre
`tests/Ors.Core.Tests/Ors.Core.Tests.csproj` y el `--filter` indicado. El
`--list-tests` final sigue dando **702** pruebas. No se modificó ninguna prueba.

## Qué afirma cada prueba

| suite | prueba | qué afirma | líneas |
|---|---|---|---|
| `BandaParabolicaTests` | `NodoEnLaBandaCasiParabolica_NoProduceOrbitaResultante` | un nodo con e = 1 + 8,9e-16 no produce órbita resultante, pero el estado en la quema sigue siendo finito | `BandaParabolicaTests.cs:27-39` |
| `BandaParabolicaTests` | `EstadoParabolicoExacto_NoProduceOrbita` | la parábola exacta (energía cero) no produce órbita | `BandaParabolicaTests.cs:47-55` |
| `BandaParabolicaTests` | `EscapeApenasFueraDeLaBanda_SePropagaPorElPuntoDeEncendido` | con e − 1 ≈ 4e-6 la cónica existe, escapa, es finita y pasa por el punto de encendido | `BandaParabolicaTests.cs:63-80` |

La guarda mutada es `ConicOrbit.cs:161-164`; el ancho, `ConicOrbit.cs:52`
(`ParabolaBand = 1e-9`).

## Tabla

| # | suite | prueba | mutación (archivo:línea) | corrida | veredicto |
|---|---|---|---|---|---|
| A | `BandaParabolicaTests` | `NodoEnLaBandaCasiParabolica_NoProduceOrbitaResultante` | `ConicOrbit.cs:161-164` guarda eliminada | FALLÓ en `BandaParabolicaTests.cs:38`: `Assert.Null Failure: Value is not null` / `Actual:   a=-97,268e3 e=1 pe=0e3 ap=∞ T=0s` | muerde |
| A' | `BandaParabolicaTests` | `EstadoParabolicoExacto_NoProduceOrbita` | `ConicOrbit.cs:161-164` guarda eliminada | FALLÓ en `BandaParabolicaTests.cs:54`: `Assert.Null Failure: Value is not null` / `Actual:   a=-1043913049376480000000e3 e=1 pe=463590,521e3 ap=∞ T=0s` | muerde |
| B | `BandaParabolicaTests` | `EscapeApenasFueraDeLaBanda_SePropagaPorElPuntoDeEncendido` | `ConicOrbit.cs:52` `1e-9` → `1e-3` | FALLÓ en `BandaParabolicaTests.cs:70`: `Assert.NotNull Failure: Value is null` | muerde |
| C | `BandaParabolicaTests` | `NodoEnLaBandaCasiParabolica_NoProduceOrbitaResultante` | `ConicOrbit.cs:52` `1e-9` → `0` | FALLÓ en `BandaParabolicaTests.cs:38`: `Assert.Null Failure: Value is not null` | muerde |
| C' | `BandaParabolicaTests` | `EstadoParabolicoExacto_NoProduceOrbita` | `ConicOrbit.cs:52` `1e-9` → `0` | FALLÓ en `BandaParabolicaTests.cs:54`: `Assert.Null Failure: Value is not null` | muerde |
| D | `BandaParabolicaTests` | las tres | `ConicOrbit.cs:52` `1e-9` → `1e-12` | `Correctas! - Con error: 0, Superado: 3, Omitido: 0, Total: 3` | **no muerde** |
| E | `BandaParabolicaTests` | las tres | `ConicOrbit.cs:52` `1e-9` → `1e-16` | 1 y 2 FALLAN (`cs:line 38` / `cs:line 54`); 3 pasa | muerde |
| F | `BandaParabolicaTests` | `NodoEnLaBandaCasiParabolica_NoProduceOrbitaResultante` | `ConicOrbit.cs:52` `1e-9` → `5e-16` | FALLÓ en `BandaParabolicaTests.cs:38`; 2 y 3 pasan | muerde (sólo esta) |
| G | `BandaParabolicaTests` | `NodoEnLaBandaCasiParabolica_NoProduceOrbitaResultante` | `ConicOrbit.cs:161` `System.Math.Abs(eccentricity - 1.0)` → `eccentricity - 1.0` (guarda de un solo lado) | FALLÓ con `System.InvalidOperationException: No se pudo crear una orbita circular valida.` en `ConicOrbit.cs:194`, vía `BandaParabolicaTests.cs:19` y `:29`; 2 y 3 pasan | muerde por el montaje, no por una aserción |

La fila C es mecánicamente idéntica a A: con `ParabolaBand = 0`,
`Math.Abs(e − 1) < 0` es siempre falso y la guarda queda como código muerto. No
aporta evidencia distinta de A; se conserva porque es la mutación que el ítem
pedía como «dejar pasar el caso límite».

## Las que no muerden, y por qué

**El ancho no está fijado en el rango que importa (fila D).** Con `1e-12` las
tres pruebas pasan. La suite fija sólo un techo —test 3 muere con `1e-3` y vive
con `1e-12`— y un piso de `8,9e-16` (test 1). Todo valor del ancho entre
~1e-15 y ~1e-6 satisface las tres pruebas, y eso contradice la justificación del
propio código (`ConicOrbit.cs:159-160`: «Ya con e = 1 + 4e-12 la conica erra el
punto de encendido en 27 m»). Una banda demasiado angosta para cumplir esa razón
pasa inadvertida: **ninguna prueba alimenta un estado con e − 1 = 4e-12**.

**Test 2 no repite a test 1, pero su diente es de dos órdenes (filas E y F).**
Con `5e-16` muere sólo test 1 y test 2 sigue verde: no es redundante. Pero su
única mordida está por debajo de `1e-16`, es decir en el borde de la precisión
del `double`, y con `1e-12`, `1e-3` o `5e-16` pasa. El estado parabólico exacto
tiene e − 1 ≠ 0 pero menor que 1e-16; la prueba discrimina el ancho sólo ahí.

**La órbita cerrada no está asertada (fila G).** Ninguna prueba comprueba que un
estado elíptico siga produciendo cónica. Una guarda de un solo lado —que
rechazaría **toda** órbita cerrada— mata únicamente a test 1, y lo hace por el
montaje: `Parking` usa `ConicOrbit.Circular`, que lanza
`InvalidOperationException` (`ConicOrbit.cs:194`, citada en
`BandaParabolicaTests.cs:19`). El rojo no viene de una aserción sino de un
`throw` de la fixture, y tests 2 y 3 quedan verdes.

## Propuesta no aplicada

Añadir a `BandaParabolicaTests.cs` dos pruebas cerraría el hueco de ancho y el de
la órbita cerrada sin tocar `src/`:

1. `EstadoConEccentricidad4e12_NoProduceOrbita`: mismo estado de test 3 pero
   `escape * (1.0 + 2e-12)`, con `TryCreate` nulo. Fija el techo útil en `1e-9`
   y pondría en rojo la fila D.
2. `OrbitaEliptica_SigueProduciendoConica`: `TryCreate` con una velocidad
   prograde menor que la circular y `Assert.NotNull`. Pondría en rojo la fila G
   por una aserción y no por la fixture.

No se aplicaron porque el encargo exige **702** pruebas al cerrar y sumar dos
cambia la cifra que el índice usa como referencia; quedan para el ítem que
decida el padre.

## Evidencia

El filtro de cada corrida fue `--filter "FullyQualifiedName~BandaParabolicaTests.<prueba>"`,
abreviado abajo como `…~`.

`text
línea base, antes de mutar:
dotnet test … --filter "FullyQualifiedName~BandaParabolicaTests"
  Correctas! - Con error:     0, Superado:     3, Omitido:     0, Total:     3, Duración: 128 ms

# A / A'  ConicOrbit.cs:161-164  guarda eliminada
  Con error Ors.Core.Tests.BandaParabolicaTests.NodoEnLaBandaCasiParabolica_NoProduceOrbitaResultante [14 ms]
  Mensaje de error:
   Assert.Null Failure: Value is not null
Expected: null
Actual:   a=-97,268e3 e=1 pe=0e3 ap=∞ T=0s
  Seguimiento de la pila:
     at Ors.Core.Tests.BandaParabolicaTests.NodoEnLaBandaCasiParabolica_NoProduceOrbitaResultante in …\BandaParabolicaTests.cs:line 38
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1

  Con error Ors.Core.Tests.BandaParabolicaTests.EstadoParabolicoExacto_NoProduceOrbita [11 ms]
  Mensaje de error:
   Assert.Null Failure: Value is not null
Expected: null
Actual:   a=-1043913049376480000000e3 e=1 pe=463590,521e3 ap=∞ T=0s
  Seguimiento de la pila:
     at Ors.Core.Tests.BandaParabolicaTests.EstadoParabolicoExacto_NoProduceOrbita in …\BandaParabolicaTests.cs:line 54
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1

  (test 3 con la guarda eliminada:)
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 22 ms

# B  ConicOrbit.cs:52  1e-9 → 1e-3
  Con error Ors.Core.Tests.BandaParabolicaTests.EscapeApenasFueraDeLaBanda_SePropagaPorElPuntoDeEncendido [7 ms]
  Mensaje de error:
   Assert.NotNull Failure: Value is null
  Seguimiento de la pila:
     at Ors.Core.Tests.BandaParabolicaTests.EscapeApenasFueraDeLaBanda_SePropagaPorElPuntoDeEncendido in …\BandaParabolicaTests.cs:line 70
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1
  (tests 1 y 2 con 1e-3:)
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 12 ms
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración:  9 ms

# C / C'  ConicOrbit.cs:52  1e-9 → 0
  Con error Ors.Core.Tests.BandaParabolicaTests.NodoEnLaBandaCasiParabolica_NoProduceOrbitaResultante [13 ms]
   Assert.Null Failure: Value is not null
Expected: null
Actual:   a=-97,268e3 e=1 pe=0e3 ap=∞ T=0s
     at …\BandaParabolicaTests.cs:line 38
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1

  Con error Ors.Core.Tests.BandaParabolicaTests.EstadoParabolicoExacto_NoProduceOrbita [9 ms]
   Assert.Null Failure: Value is not null
     at …\BandaParabolicaTests.cs:line 54
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1
  (test 3 con 0:)
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 13 ms

# D  ConicOrbit.cs:52  1e-9 → 1e-12  (no muerde)
dotnet test … --filter "FullyQualifiedName~BandaParabolicaTests"
  Correctas! - Con error:     0, Superado:     3, Omitido:     0, Total:     3, Duración: 24 ms

# E  ConicOrbit.cs:52  1e-9 → 1e-16
  Con error Ors.Core.Tests.BandaParabolicaTests.NodoEnLaBandaCasiParabolica_NoProduceOrbitaResultante [14 ms]
     at …\BandaParabolicaTests.cs:line 38
  Con error Ors.Core.Tests.BandaParabolicaTests.EstadoParabolicoExacto_NoProduceOrbita [13 ms]
     at …\BandaParabolicaTests.cs:line 54
  (test 3 con 1e-16:)
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 16 ms

# F  ConicOrbit.cs:52  1e-9 → 5e-16  (separa test 1 de test 2)
  Con error Ors.Core.Tests.BandaParabolicaTests.NodoEnLaBandaCasiParabolica_NoProduceOrbitaResultante [8 ms]
   Assert.Null Failure: Value is not null
     at …\BandaParabolicaTests.cs:line 38
  (tests 2 y 3 con 5e-16:)
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración:  4 ms
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración:  7 ms

# G  ConicOrbit.cs:161  Abs(e - 1.0) → (e - 1.0)
  Con error Ors.Core.Tests.BandaParabolicaTests.NodoEnLaBandaCasiParabolica_NoProduceOrbitaResultante [7 ms]
   System.InvalidOperationException: No se pudo crear una orbita circular valida.
     at Ors.Core.Orbital.ConicOrbit.Circular(Double radius, Double gravitationalParameter, Double time, Double phase) in …\src\Ors.Core\Orbital\ConicOrbit.cs:line 194
     at Ors.Core.Tests.BandaParabolicaTests.get_Parking in …\BandaParabolicaTests.cs:line 19
     at Ors.Core.Tests.BandaParabolicaTests.NodoEnLaBandaCasiParabolica_NoProduceOrbitaResultante in …\BandaParabolicaTests.cs:line 29
  (tests 2 y 3 con la guarda de un solo lado:)
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración:  4 ms
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración:  7 ms

# restaurado, recompilado y verificado por fecha del binario
got tests\Ors.Core.Tests\bin\Debug\net8.0\Ors.Core.dll
  binario antes de recompilar:  29/11/2026 18:52:41
  binario despues de recompilar: 29/11/2026 18:55:43
dotnet test … --filter "FullyQualifiedName~BandaParabolicaTests"
  Correctas! - Con error:     0, Superado:     3, Omitido:     0, Total:     3, Duración: 9 ms
dotnet test … --list-tests  -> 702
`

## `src/` idéntico

`text
src, 91 archivos fuente, SHA-256 agregado antes:   8FE9C2C9D53BC447296CF9B93C91E330528186628AFCC9E03F360066242CD928
src, 91 archivos fuente, SHA-256 agregado después: 8FE9C2C9D53BC447296CF9B93C91E330528186628AFCC9E03F360066242CD928
src/Ors.Core/Orbital/ConicOrbit.cs, SHA-256:       1193D9CC21F1E0A40CE430C12C7FF51D2D7F55370C14DF06EA761354B965EEC7
`

El `dotnet build` deja los `.cs` generados bajo `src/Ors.Core/obj/Debug/net8.0`
(`AssemblyAttributes`, `AssemblyInfo`, `GlobalUsings`); son salida de
compilación, no fuente, y quedan fuera del agregado. El agregado es SHA-256 de la
lista ordenada de `ruta + hash` de los 91 `.cs` fuente.

## Key Learnings

- Las tres pruebas muerden, pero el ancho de la banda sólo está acotado por
  arriba (`1e-3` mata, `1e-12` no): el piso útil que el propio comentario
  justifica (`4e-12`) no tiene prueba.
- `EstadoParabolicoExacto` no repite a `NodoEnLaBanda` —`5e-16` las separa—
  pero su única mordida vive por debajo de `1e-16`, en el borde del `double`.
- Ninguna prueba aserta que una órbita cerrada sobreviva a la guarda: una guarda
  de un solo lado mata sólo a la primera prueba y lo hace por el `throw` de la
  fixture, no por una aserción.
