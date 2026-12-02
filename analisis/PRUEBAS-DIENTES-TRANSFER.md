# Dientes de las cifras de transferencia

Ítem 365. Las cuatro cifras que el jugador lee en el HUD —`quema 8,5 s`,
`dv 811 m/s (+595 +216)`, `ventana en 0,3 h`, `viaje 12,4 h`— salen de
`TransferPlanner`, `ManoeuvreNode.BurnDuration` y la búsqueda de fase.
Dieciocho mutaciones en `src/Ors.Core/`: doce muerden y seis eran huecos.
Cada hueco se cerró con una aserción mínima y la mutación se repitió hasta el
rojo. La suite pasó de **741** a **747** pruebas: seis nuevas, cinco en
`TransferTests` y una en `ManoeuvreTests`.

El filtro usado fue
`--filter "FullyQualifiedName~TransferTests|FullyQualifiedName~ManoeuvreTests|FullyQualifiedName~BurnAutopilotTests"`,
que también alcanza a `DockedTransferTests` y `ResourceTransferTests` por el
`~`: 53 pruebas al abrir, 59 al cerrar.

## Tabla

| # | cifra del HUD | rama (archivo:línea) | mutación | corrida | veredicto |
|---|---|---|---|---|---|
| 1 | `dv` (+595) | `Orbital/TransferPlanner.cs:146` | `2.0 * r2` → `2.0 * r1` en la salida | FALLÓ en `TransferTests.cs:36`: `Actual: -1121,4875890888395` | muerde |
| 2 | `dv` (+216) | `Orbital/TransferPlanner.cs:147` | `2.0 * r1` → `2.0 * r2` en la llegada | verde: `Superado: 53` | **hueco** → cerrado con `:51` |
| 3 | `dv` total | `Orbital/TransferPlanner.cs:50` | `+` → `-` entre salida y llegada | FALLÓ en `TransferTests.cs:164`: `Expected: 810,863594` / `Actual: 379,122083` | muerde |
| 4 | `viaje` | `Orbital/TransferPlanner.cs:138` | `(r1 + r2) * 0.5` → `r1 + r2` | FALLÓ en `TransferTests.cs:155`: `Expected: 414970` / `Actual: 829940` | muerde |
| 5 | `viaje` | `Orbital/TransferPlanner.cs:150-151` | `System.Math.PI` → `MathUtil.Tau` | FALLÓ en `TransferTests.cs:60`: `Actual: 89182,529300800757` | muerde |
| 6 | `fase` | `Orbital/TransferPlanner.cs:154` | `MeanMotion(r2, mu)` → `MeanMotion(r1, mu)` | FALLÓ en `TransferTests.cs:109`: `Expected: 0,3` / `Actual: 0,2` | muerde |
| 7 | `fase` | `Orbital/KeplerSolver.cs:42` | `a * a * a` → `a * a` | FALLÓ en `ManoeuvreTests.cs:28`: `Expected: 414970` / `Actual: -1` | muerde (cascada) |
| 8 | `fase` | `Orbital/TransferPlanner.cs:159` | `PI - n*t` → `PI + n*t` | FALLÓ en `TransferTests.cs:71`: `Actual: -112,7909717390196` | muerde |
| 9 | `ventana` | `Orbital/TransferPlanner.cs:269-270` | `target - ship` → `ship - target` en `PhaseAt` | verde: `Superado: 53` | **hueco** → cerrado con `:144` |
| 10 | `ventana` | `Orbital/TransferPlanner.cs:71` | `NextWindowTime - now` → `+ now` | verde: `Superado: 53` | **hueco** → cerrado con `:95` |
| 11 | `ventana` | `Orbital/TransferPlanner.cs:293` | `3.0 * Max(periodos)` → `0.25 * Max(periodos)` | verde: `Superado: 53` | **hueco** → cerrado con `:324` |
| 12 | `ventana` | `Orbital/TransferPlanner.cs:294` | `horizon / 4000.0` → `horizon / 4.0` | verde: `Superado: 53` | **hueco** → cerrado con `:109` |
| 13 | `ventana` | `Orbital/TransferPlanner.cs:305-306` | quitar la guarda `Math.Abs(current - previous) < PI` | FALLÓ en `TransferTests.cs:122`: `error de fase 3,141592653589789` | muerde |
| 14 | `ventana` | `Orbital/TransferPlanner.cs:334` | `negative == lowNegative` → `!=` en la bisección | FALLÓ en `TransferTests.cs:122`: `error de fase 0,5957143180909612` | muerde |
| 15 | `sin plan` | `Orbital/TransferPlanner.cs:259` | `Math.Abs(r2 - r1) < 1.0` → `> 1.0` | FALLÓ en `TransferTests.cs:188`: `Expected: null` / `Actual: Hohmann 500000 -> 500000 m` | muerde |
| 16 | `quema` | `Orbital/ManoeuvreNode.cs:120` | `Exp(dv / (isp * G0))` → `Exp(dv / isp)` | FALLÓ en `ManoeuvreTests.cs:186`: `Expected: 1,884431` / `Actual: 15,855918` | muerde |
| 17 | `quema` | `Orbital/ManoeuvreNode.cs:122` | `fuel / massFlow` → `fuel * massFlow` | FALLÓ en `ManoeuvreTests.cs:186`: `Expected: 1,884431` / `Actual: 0,0145` | muerde |
| 18 | `quema` | `Orbital/ManoeuvreNode.cs:110` | `TotalDeltaV <= 0` → `< 0` en la guarda de cero | verde: `Superado: 53` | **hueco** → cerrado con `:232` |

La mutación 7 se dejó como evidencia de que el movimiento medio también mueve
la cifra, pero no sirve para aislarla: rompe la construcción de `ConicOrbit` en
toda la suite. La 6 aplica el mismo error en el único punto que produce la fase.

## Los seis huecos

Los seis sobrevivieron porque cada prueba medía con la misma pieza que mutaba,
o porque el fixture fijaba el caso degenerado:

- **2 — llegada.** `DeltaVTotal_SumaSalidaYCircularizacion` compara el total
  contra la suma de las dos propiedades: si la llegada cambia, las dos cambian.
  Nadie afirmaba el valor. La aserción `TransferTests.cs:51` fija
  `215,0 < ArrivalDeltaV < 217,0` (215,9 m/s, el `+216` del HUD, con
  `v2 * (1 - sqrt(2*r1/(r1+r2)))`). Con ella la mutación da `Actual: -114,53`.
- **9 — fase.** `EnLaVentana_LaFaseCoincide` mide la fase con
  `TransferPlanner.PhaseAt`, la misma función que busca la ventana: invertida,
  la ventana se busca para la geometría espejada y la prueba sigue verde. La
  aserción `:144` mide el ángulo con las posiciones de las dos órbitas. Con
  ella la mutación da `error de fase geometrica 2,346`.
- **10 — espera.** Todas las pruebas pasan `now: 0`, así que restar y sumar dan
  lo mismo. La aserción `:95` pregunta en la propia ventana: la espera es cero.
  Con ella la mutación da `Expected: 0` / `Actual: 1824,044732`.
- **11 — horizonte.** Ningún fixture dependía de él: la Luna se encuentra a los
  912 s, y la prueba de órbitas casi iguales acepta tanto una ventana como
  infinito. La aserción `:324` pide la ventana heliocéntrica Tierra-Marte
  (sinódico de 780 días, dentro de los tres periodos y fuera del cuarto). Con
  ella la mutación da `sin ventana: ∞`.
- **12 — paso de muestreo.** Con un paso mil veces más grueso la bisección
  encuentra otra raíz de la fase: sigue siendo una ventana válida, pero no la
  primera, y `WaitTime` pasa de 912 s a 67,5 h. La aserción `:109` fija la
  cifra del HUD (`0,3 h`) y con ella la mutación da `Expected: 0,3` /
  `Actual: 67,5`.
- **18 — guarda de cero.** Con motor encendido la guarda es redundante
  (`Exp(0) = 1`, combustible 0). Solo es observable con delta-v cero **y** sin
  motor: sin guarda el HUD imprime "sin motor encendido" en una maniobra que no
  quema nada. La aserción `ManoeuvreTests.cs:232` pide `0,0` y con ella la
  mutación da `Actual: ∞`.

## Lo que no se auditó

- **El redondeo no está en el núcleo.** Las cifras se redondean con formatos
  `:0.0` y `:0` en `game/Scripts/Hud.Format.cs:56`, `:69`, `:85-86`, fuera de
  la superficie mutable de esta unidad (`game/` no se toca). Sin esas cadenas,
  los números del núcleo son crudos.
- **El `Sin`/`Cos` de la posición no se mutó.** La dirección de la posición que
  alimenta la fase sale de `Orbital/KeplerSolver.cs:220-221`
  (`PositionAtTrueAnomaly`), compartida por todas las órbitas; una mutación ahí
  no aísla una cifra de la transferencia. Queda como riesgo de la mecánica
  orbital, no de esta unidad.
- **Ramas de dibujo, no de cifra:** `TransferPlanner.cs:161` (excentricidad) y
  `:166-167` (argumento del periapsis y anomalía) solo alimentan la elipse de
  transferencia. Quedan sin mutar: ninguna de las cuatro cifras las lee.

## Evidencia

`text
# línea base, con las pruebas que ya existían
dotnet test... --filter "…TransferTests|…ManoeuvreTests|…BurnAutopilotTests"
  Correctas! - Con error:     0, Superado:    53, Omitido:     0, Total:    53, Duración: 640 ms

# 1  TransferPlanner.cs:146  2.0 * r1
  Con error Ors.Core.Tests.TransferTests.TierraLuna_QuemaDeSalida [29 ms]
  Mensaje de error:
Actual: -1121,4875890888395
     at Ors.Core.Tests.TransferTests.TierraLuna_QuemaDeSalida in …\TransferTests.cs:line 36
Con error! - Con error:     3, Superado:    56, Omitido:     0, Total:    59, Duración: 3 s

# 2  TransferPlanner.cs:147  2.0 * r2, antes de la aserción nueva
  Correctas! - Con error:     0, Superado:    53, Omitido:     0, Total:    53, Duración: 536 ms
# 2  repetida con TransferTests.cs:51
  Con error Ors.Core.Tests.TransferTests.TierraLuna_CircularizacionAlLlegar [69 ms]
  Mensaje de error:
Range:  (215 - 217)
Actual: -114,52784202034884
     at Ors.Core.Tests.TransferTests.TierraLuna_CircularizacionAlLlegar in …\TransferTests.cs:line 51
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 69 ms

# 3  TransferPlanner.cs:50  Abs(salida) - Abs(llegada)
  Con error Ors.Core.Tests.TransferTests.DeltaVTotal_SumaSalidaYCircularizacion [1 ms]
  Mensaje de error:
Expected: 810,86359400000003 (rounded from 810,86359387380583)
Actual:   379,12208299999998 (rounded from 379,12208343243526)
     at …TransferTests.cs:line 164
Con error! - Con error:     1, Superado:    58, Omitido:     0, Total:    59, Duración: 531 ms

# 4  TransferPlanner.cs:138  transferAxis = r1 + r2
  Con error Ors.Core.Tests.TransferTests.ElipseDeTransferencia_TocaLosDosRadios [1 ms]
Expected: 414970 (rounded from 414970,00000000006)
Actual:   829940 (rounded from 829939,99999999942)
     at …TransferTests.cs:line 155
  Con error Ors.Core.Tests.TransferTests.TierraLuna_DuracionDeLaTransferencia [3 ms]
Actual: 126123,14246392837
     at …TransferTests.cs:line 60
Con error! - Con error:     5, Superado:    54, Omitido:     0, Total:    59, Duración: 656 ms

# 5  TransferPlanner.cs:150  MathUtil.Tau
  Con error Ors.Core.Tests.TransferTests.TierraLuna_DuracionDeLaTransferencia [4 ms]
Actual: 89182,529300800757
     at …TransferTests.cs:line 60
Con error! - Con error:     3, Superado:    56, Omitido:     0, Total:    59, Duración: 655 ms

# 6  TransferPlanner.cs:154  MeanMotion(r1, mu)
  Con error Ors.Core.Tests.TransferTests.TierraLuna_LaVentanaEsLaPrimera [1 ms]
Expected: 0,29999999999999999 (rounded from 0,29999999999999999)
Actual:   0,20000000000000001 (rounded from 0,24892453670605544)
     at …TransferTests.cs:line 109
Con error! - Con error:     1, Superado:    58, Omitido:     0, Total:    59, Duración: 673 ms

# 7  KeplerSolver.cs:42  a * a
  Con error Ors.Core.Tests.ManoeuvreTests.NodoNulo_MantieneLaOrbita [1 ms]
Expected: 414970 (rounded from 414969,99999999994)
Actual:   -1 (rounded from -1,0000048196487443)
     at …ManoeuvreTests.cs:line 28

# 8  TransferPlanner.cs:159  PI + n * transferTime
  Con error Ors.Core.Tests.TransferTests.TierraLuna_AnguloDeFaseNecesario [12 ms]
Actual: -112,7909717390196
     at …TransferTests.cs:line 71
Con error! - Con error:     2, Superado:    57, Omitido:     0, Total:    59, Duración: 969 ms

# 9  TransferPlanner.cs:269-270  ship - target, antes de la aserción nueva
  Correctas! - Con error:     0, Superado:    53, Omitido:     0, Total:    53, Duración: 534 ms
# 9  repetida con TransferTests.cs:144
  Con error Ors.Core.Tests.TransferTests.EnLaVentana_LaFaseGeometricaCoincide [49 ms]
  Mensaje de error:
   error de fase geometrica 2,3460376604400666
     at …TransferTests.cs:line 144
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 49 ms

# 10  TransferPlanner.cs:71  NextWindowTime + now
  Correctas! - Con error:     0, Superado:    53, Omitido:     0, Total:    53, Duración: 526 ms
# 10  repetida con TransferTests.cs:95
  Con error Ors.Core.Tests.TransferTests.EsperarHastaLaVentana_EsCeroEnLaVentana [299 ms]
  Mensaje de error:
Expected: 0 (rounded from 0)
Actual:   1824,0447322110001 (rounded from 1824,0447322111031)
     at …TransferTests.cs:line 95
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 299 ms

# 11  TransferPlanner.cs:293  0.25 * Max(periodos)
  Correctas! - Con error:     0, Superado:    53, Omitido:     0, Total:    53, Duración: 690 ms
# 11  repetida con TransferTests.cs:324
  Con error Ors.Core.Tests.TransferTests.TierraMarte_LaVentanaSeEncuentraDentroDelHorizonte [54 ms]
  Mensaje de error:
   sin ventana: ∞
     at …TransferTests.cs:line 324
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 54 ms

# 12  TransferPlanner.cs:294  horizon / 4.0
  Correctas! - Con error:     0, Superado:    53, Omitido:     0, Total:    53, Duración: 513 ms
# 12  repetida con TransferTests.cs:109
  Con error Ors.Core.Tests.TransferTests.TierraLuna_LaVentanaEsLaPrimera [1 ms]
Expected: 0,29999999999999999 (rounded from 0,29999999999999999)
Actual:   67,5 (rounded from 67,450719760038723)
     at …TransferTests.cs:line 109
Con error! - Con error:     1, Superado:    58, Omitido:     0, Total:    59, Duración: 679 ms

# 13  TransferPlanner.cs:305-306  sin la guarda de salto
  Con error Ors.Core.Tests.TransferTests.EnLaVentana_LaFaseCoincide [< 1 ms]
  Mensaje de error:
   error de fase 3,141592653589789
     at …TransferTests.cs:line 122
Con error! - Con error:     3, Superado:    56, Omitido:     0, Total:    59, Duración: 535 ms

# 14  TransferPlanner.cs:334  negative != lowNegative
  Con error Ors.Core.Tests.TransferTests.EnLaVentana_LaFaseCoincide [< 1 ms]
  Mensaje de error:
   error de fase 0,5957143180909612
     at …TransferTests.cs:line 122
Con error! - Con error:     2, Superado:    57, Omitido:     0, Total:    59, Duración: 665 ms

# 15  TransferPlanner.cs:259  Math.Abs(r2 - r1) > 1.0
  Con error Ors.Core.Tests.TransferTests.OrbitasCoincidentes_NoProducenPlan [34 ms]
Expected: null
Actual:   Hohmann 500000 -> 500000 m: dv 0 m/s, tiempo 0,3 h, fase 0,0°
     at …TransferTests.cs:line 188
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 34 ms

# 16  ManoeuvreNode.cs:120  Exp(dv / isp)
  Con error Ors.Core.Tests.ManoeuvreTests.DuracionDeQuema_SigueLaEcuacionDelCohete [2 ms]
Expected: 1,884431 (rounded from 1,8844311515254966)
Actual:   15,855918000000001 (rounded from 15,855917970869683)
     at …ManoeuvreTests.cs:line 186
Con error! - Con error:     1, Superado:    14, Omitido:     0, Total:    15, Duración: 126 ms

# 17  ManoeuvreNode.cs:122  fuel * massFlow
  Con error Ors.Core.Tests.ManoeuvreTests.DuracionDeQuema_SigueLaEcuacionDelCohete [1 ms]
Expected: 1,884431 (rounded from 1,8844311515254966)
Actual:   0,014500000000000001 (rounded from 0,014500085807367624)
     at …ManoeuvreTests.cs:line 186
Con error! - Con error:     1, Superado:    14, Omitido:     0, Total:    15, Duración: 125 ms

# 18  ManoeuvreNode.cs:110  TotalDeltaV < 0, antes de la aserción nueva
  Correctas! - Con error:     0, Superado:    53, Omitido:     0, Total:    53, Duración: 526 ms
# 18  repetida con ManoeuvreTests.cs:232
  Con error Ors.Core.Tests.ManoeuvreTests.ManiobraNula_SinMotor_TampocoConsumeTiempo [30 ms]
Expected: 0 (rounded from 0)
Actual:   ∞ (rounded from ∞)
     at …ManoeuvreTests.cs:line 232
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 30 ms

# todas restauradas, recompiladas y corridas
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj
  Correctas! - Con error:     0, Superado:   747, Omitido:     0, Total:   747, Duración: 14 s
`

## `src/` idéntico

`text
src, 91 archivos fuente, SHA-256 agregado antes:   DC2D3343D28CB57762B3A3F951E6342985AB68C5819EE46B958A8B450422D163
src, 91 archivos fuente, SHA-256 agregado después: DC2D3343D28CB57762B3A3F951E6342985AB68C5819EE46B958A8B450422D163

Ors.Core.dll, SHA-256 antes de mutar:  28014A1D7E345CE47F6E5FAEA58E74EBD1D80E6B4743865E0C77375B7B1A1562
Ors.Core.dll, SHA-256 después de revertir y recompilar: 28014A1D7E345CE47F6E5FAEA58E74EBD1D80E6B4743865E0C77375B7B1A1562
(fecha del archivo después de recompilar: 2026-11-30 01:08:02; antes de mutar: 2026-11-30 00:19:09)
`

El agregado es SHA-256 de la lista ordenada de `ruta + hash` de los 91 `.cs`
fuente; `bin/` y `obj/` quedan fuera. Igualar el hash de la DLL con la fecha
nueva prueba que la recompilación ocurrió y que el binario corresponde al
código revertido, no al mutado.

## Key Learnings

- Un total que se calcula con sus propios sumandos no fija ningún sumando: la
  prueba del `dv` total siguió verde con la llegada invertida, y el `+216` del
  HUD no tenía una sola aserción numérica.
- La fase medida con la misma función que busca la ventana es un espejo: el
  signo invertido produce otra ventana coherente consigo misma. Hay que medirla
  con las posiciones de las órbitas.
- `now: 0` en todos los fixtures convierte una resta en una suma y esconde el
  signo de la espera; el caso degenerado (delta-v cero sin motor) esconde la
  guarda que decide entre `0,0 s` e infinito.
