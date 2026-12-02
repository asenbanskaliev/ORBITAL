# Arrastre del ascenso: las tres cifras del ítem 402

El banco informa una pérdida por arrastre del costeo de **11 127 m** para la pila
mínima, contra **2 128 m** antes del ítem 401 (`BalanceMarginTests.cs:65-70`):
**5,2 veces**. Este documento
responde si ese salto es física o proyección inflada, con tres mediciones
independientes: el cálculo a mano, el trabajo del arrastre medido en el
simulador y la cifra del banco.

**Aclaración de vehículo.** La cifra de 11 127 m no pertenece a un bietapa de
`ExampleVessels` —esa clase no arma un bietapa—: es la constante
`PerdidaDelCosteo` de `tests/Ors.Core.Tests/BalanceMarginTests.cs:76`, y la nave
que la produce es `PilaMinima` (`BalanceMarginTests.cs:376-401`): Kolibri,
tanque 1×2, cápsula de 4 t, paracaídas y aleta; 9,97 t cargadas, 5,47 t secas.
Se mide esa nave, que es la que el banco vuela. El bietapa de referencia del
núcleo es `SampleVessel.TwoStage`, y el banco no le mide arrastre.

## Las tres cifras

| Procedimiento | Trabajo del arrastre | Altura equivalente |
| --- | ---: | ---: |
| Cálculo a mano, 4 tramos (abajo) | 515 800 kJ | **5 279 m** |
| Trapecios con la tabla de 5 s | 532 349 kJ | **5 448 m** (−0,8 %) |
| Simulador, paso de 0,1 s | 536 555 kJ (536,6 MJ) | **5 492 m** |
| Banco (`BalanceMarginTests.cs:76`) | — | **11 127 m** |

La altura equivalente es `W / (m·g)` con `m = 9,97 t` y `g = 9,8 m/s²`; el
trabajo está en kJ porque la fuerza del modelo se integra en t·m/s². Mano y
simulador coinciden dentro del **4 %**: no hay divergencia entre ellos. La
diferencia grande es entre el simulador y el banco: **+103 %**, y no es arrastre.

## Cálculo a mano

Perfil medido del vuelo (altura sobre el mar, densidad de
`World/CelestialBody.cs:66-75`, `ρ(h) = (e^(−10·h/30000) − e^(−10))·0,005`):

| t (s) | h (km) | v_rel (m/s) | A (m²) | ρ | F = 1,5·A·ρ·v² (kN) |
| ---: | ---: | ---: | ---: | ---: | ---: |
| 0 | 1,51 | 46,0 | 2,03 | 0,00303 | 19,5 |
| 5 | 1,57 | 39,9 | 4,57 | 0,00297 | 32,4 |
| 10 | 1,72 | 45,3 | 3,42 | 0,00282 | 29,7 |
| 20 | 2,26 | 65,7 | 2,85 | 0,00236 | 43,6 |
| 30 | 3,01 | 85,1 | 2,60 | 0,00183 | 51,7 |
| 40 | 3,97 | 109,1 | 2,01 | 0,00133 | 47,7 |
| 50 | 5,22 | 142,9 | 2,03 | 0,00088 | 54,7 |
| 60 | 6,83 | 185,2 | 2,04 | 0,00051 | 53,9 |
| 70 | 8,93 | 247,6 | 2,03 | 0,00025 | 47,6 |
| 78 | 11,12 | 337 | 2,01 | 0,00010 | 26,0 |

`W = ∫ F·v_rel·dt`, promediando fuerza y velocidad relativa por tramo:

> Nota sobre las primeras filas: en t = 0 el vuelo arranca con velocidad inercial
> cero y el aire de la Tierra rota a 45,8 m/s (período 43 200 s, radio 314 970 m),
> así que el flujo llega de costado y A vale 2,03 m² en vez de 1,50. Ese viento de
> arranque aporta 122 m de los 5 279 m; no cambia el resultado, pero el 401 lo
> amplifica porque la silueta de costado es mayor.

| Tramo | Δt (s) | F medio (kN) | v_rel medio (m/s) | W (kJ) | Δh (m) |
| --- | ---: | ---: | ---: | ---: | ---: |
| 0–10 | 10 | 27 | 44 | 11 900 | 122 |
| 10–40 | 30 | 45 | 76 | 102 600 | 1 050 |
| 40–78 (quema) | 38 | 48 | 200 | 364 800 | 3 733 |
| 78–107 (costa al apogeo) | 29 | 7 | 180 | 36 500 | 374 |
| **Total** | | | | **515 800** | **5 279** |

Ejemplo de una fila, para que la cuenta se pueda repetir: a los 60 s,
`1,5 · 2,04 m² · 0,00051 · (185,2 m/s)² = 53,4 kN`, que es la fuerza de la
tabla. La reconstrucción por trapecios con las 23 muestras de 5 s da
532 349 kJ (5 448 m); el integrador de 0,1 s da 536 555 kJ (5 492 m). El cálculo
a mano queda a **3,9 %** del simulador, y la tabla de 5 s a **0,8 %**.

**Lo que no es arrastre en las 11 127 m.** La cifra del banco es
`25 000 − 13 873`, y mezcla dos marcos:

- **1 569 m son el terreno del sitio de lanzamiento.** El apogeo real es
  **15 442 m sobre el mar** y **13 873 m sobre el terreno**; el objetivo de
  25 000 m de `AscentGuidance` se mide sobre el mar
  (`targetRadius = Radius + TargetAltitude`). La diferencia es la altura del
  terreno en el apogeo (1 510 m en el despegue). Con **cero arrastre**, el
  mismo perfil alcanza 24 993 m sobre el mar y sigue dando 23 429 m sobre el
  terreno: el banco le atribuiría **1 571 m de "arrastre" a un vuelo sin
  arrastre**.
- **El resto es un objetivo que el piloto ya no alcanza.** Con la fórmula de
  área anterior el piloto cortaba a los 73,0 s en 14 153 m con apoapsis
  calculado de 25 008 m. Con el área del 401 el apoapsis calculado nunca llega
  a 25 km: el motor se queda sin combustible a los 78,0 s en 11 116 m y el
  apogeo cae a 15 442 m. No hay corte; hay agotamiento. El comentario de
  `BalanceMarginTests.cs:60-63` ("el piloto corta cuando el apoapsis calculado
  llega a 25 000") no describe este vuelo.

## Qué pasó con el arrastre: los contrapositivos

Se voló el mismo perfil con cuatro modelos de área, en copias del núcleo fuera
del repositorio:

| Área frontal | Corte del piloto | Apogeo (mar) | Apogeo (terreno) | Trabajo hasta el apogeo (m equiv.) | Coste en apogeo (m) |
| --- | ---: | ---: | ---: | ---: | ---: |
| Sin arrastre | 56,5 s | 24 993 m | 23 429 m | 0 | 0 |
| Anterior: 0,25·ancho² = 1,00 m² | 73,0 s | 24 420 m | 22 848 m | 4 125 m | **573 m** |
| Ítem 401: silueta expuesta = 1,50 m² de frente | no corta | 15 442 m | 13 873 m | 5 492 m | **9 551 m** |
| Unión geométrica, mismo coeficiente 0,5 | no corta | 21 022 m | 19 449 m | 5 305 m | **3 971 m** |

El contrafactual de área anterior reproduce la cifra vieja: 22 848 m de terreno
contra los 22 872 m del comentario (24 m, 0,1 %).

Dos lecturas de esta tabla:

1. **El trabajo del arrastre subió 1,33×, no 5×.** De 4 125 a 5 492 m
   equivalentes. El apogeo, en cambio, cayó 8 978 m. La diferencia no es un
   error de integración: es un umbral. La pila mínima está en el borde; con el
   área del 401 la fuerza de arrastre en aire denso (30–50 kN contra 147 kN de
   empuje) le come la velocidad justa para que el apoapsis calculado no alcance
   el disparador de corte. El piloto sigue quemando hasta agotar el
   combustible, cinco segundos más abajo, y el apogeo se derrumba. Un 33 % más
   de energía perdida produce un 1 567 % más de coste en apogeo: eso es
   física de un vehículo marginal, no una proyección inflada.
2. **La proyección sí tiene un exceso propio.** Con el mismo coeficiente 0,5,
   sumar la unión geométrica de las siluetas en vez de la prueba binaria de
   sombra recupera **5 580 m** de apogeo (15 442 → 21 022 m) con un trabajo casi
   igual (5 305 contra 5 492 m, −3,4 %). El exceso está en la sombra, no en el
   coeficiente.

## Dónde está el exceso de proyección, con línea y número

`Vessel.FrontalArea` (`src/Ors.Core/Parts/Vessel.cs:269-270`) es
`0,5 · ThermalModel.ExposedLength(...)`. `ExposedLength`
(`src/Ors.Core/Physics/ThermalModel.cs:159-186`) suma el ancho proyectado de
cada pieza **no tapada**, y la sombra es binaria: una pieza tapa a otra solo si
se cruzan de costado más de `epsilon`
(`ThermalModel.cs:443-444`: `Min(...) − Max(...) > epsilon`). No hay sombra
parcial, aunque el comentario lo declara
(`Vessel.cs:257-263`). A 5° de ángulo de ataque el solape se pierde y todas las
piezas empiezan a aportar su ancho completo.

Comparación contra la unión geométrica de los mismos rectángulos, con el mismo
coeficiente 0,5:

| Ángulo desde la cola | Modelo 401 | Unión geométrica | Exceso |
| ---: | ---: | ---: | ---: |
| 0° | 1,500 m² | 1,500 m² | 0 % |
| 5° | 2,123 m² | 1,625 m² | **+31 %** |
| 10° | 2,230 m² | 1,738 m² | +28 % |
| 20° | 2,392 m² | 1,966 m² | +22 % |
| 30° | 4,098 m² | 2,366 m² | **+73 %** |
| 45° | 4,243 m² | 2,828 m² | +50 % |
| 90° | 3,000 m² | 3,000 m² | 0 % |

En el tramo que domina el trabajo (40–78 s), el ángulo de ataque es 0,2–1,5° y
el área usada es ~2,02 m² contra una unión de ~1,55 m²: **+30 %**. Ese es el
exceso de costado.

El otro aporte del 401 es el **coeficiente aplicado a la aleta**. De frente, la
silueta expuesta de la pila es **3 m** (`ThermalModel.cs:181`): 2 m del
paracaídas más **1 m de la aleta**. Multiplicada por 0,5 da 1,50 m²; sin la
aleta daría 1,00 m², exactamente la fórmula anterior. La aleta es una placa
plana: de canto no aporta un cono de 45°, aporta su espesor. El 401 le cobra un
metro de contorno frontal, y ese +0,5 m² (50 %) es lo que empuja a la pila por
el umbral del corte.

El eje del flujo **no** es el problema: se toma de la velocidad relativa al
aire llevada al marco local (`FlightSimulator.cs:519-527`) y es el correcto.
El coeficiente 0,5 tampoco: es el del cono de 45° de la referencia
(`Vessel.cs:242`) y deja la nave de frente en 1,5 m², por debajo del área
frontal geométrica de una pila de 2 m (π·1² = 3,14 m²). A 45° da 4,23 m²,
también por debajo de la silueta geométrica (6 m × 2 m = 12 m²).

## Veredicto

**Mixto, con el arrastre real y la cifra del banco mal etiquetada.**

- El salto de 5,2× **no** es cinco veces más arrastre: el trabajo subió 1,33×.
  Es un efecto de umbral del vehículo marginal, con el piloto pasando de cortar
  a los 73 s a agotar el combustible a los 78 s.
- La proyección tiene un exceso real de **+25 a +30 %** en el ascenso por la
  sombra binaria, más un **+50 %** de área de frente por cobrarle a la aleta un
  contorno de cono. La sombra binaria explica por sí sola 5 580 m de los
  9 551 m de caída de apogeo (el contrafactual de unión conserva la aleta y su
  1,5 m² de frente); el aporte de la aleta no se midió por separado, pero es el
  metro de contorno que separa 1,5 m² de los 1,0 m² anteriores.
- Las 11 127 m no son trabajo de arrastre: 1 569 m son el terreno del sitio y
  el resto es la distancia a un objetivo que el vuelo ya no alcanza. El
  verdadero trabajo del arrastre es **536,6 MJ**, equivalentes a **5 492 m**.

## Recomendación, con su respaldo

1. **No tocar `DragConstant = 1,5` (`Physics/DragModel.cs:33`) ni
   `FrontalShapeCoefficient = 0,5` (`Parts/Vessel.cs:242`).** El primero es la
   constante de la referencia (fila 3 de; el segundo deja
   las áreas por debajo de la silueta geométrica. Ninguno de los dos es el
   exceso.
2. **Corregir la sombra, no el coeficiente.** Calcular la silueta como unión
   (ya implementada en el ítem 403: `ThermalModel.ExposedLength` devuelve la
   medida de la unión, sin `IsShadowed`), y dar a las piezas planas
   (aleta) un factor de forma en vez de un contorno de cono. Respaldo medido:
   solo la unión, con el mismo 0,5, sube el apogeo de 15 442 a **21 022 m**
   sobre el mar y deja el trabajo en 5 305 m; el margen del banco pasaría de
   3 873 a **9 449 m**. Si se aplica, va con prueba primero —un caso a 5° en
   `FrontalAreaTests` que espere 1,63 m² y no 2,12— y con el banco re-medido
   (`PerdidaDelCosteo`, `MargenDeReferencia`, `NewPartsCareerTests`).
   **No se aplica en esta unidad**: `ExposedLength` también alimenta la
   absorción de calor (`FlightSimulator.cs:549-559`), así que el cambio mueve
   el térmico, una mecánica que el ítem 402 no menciona. Esa decisión es del
   dueño del balance.
3. **Re-etiquetar la constante del banco.** Si se conserva 11 127 m como pin
   del apogeo, llamarla "déficit del apogeo contra el objetivo", no "pérdida
   por arrastre", y separar el terreno (1 569 m) del objetivo. Mejor: afirmar el
   apogeo sobre el mar (15 442 m) y el estado real del corte —el piloto no
   corta; el combustible se agota a los 78,0 s—, que es lo que la prueba
   realmente vigila.

## Key Learnings

- **El trabajo del arrastre subió 1,33× (4 125 → 5 492 m), no 5×.** El salto de
  11 127 m es un umbral del vehículo: con el área del 401 el apoapsis calculado
  no llega a los 25 km, el piloto no corta y agota el combustible a los 78 s.
- **La cifra del banco mezcla marcos:** 11 127 = 1 569 m de terreno + 9 558 m
  de déficit contra un objetivo sobre el mar. Un vuelo sin arrastre ya "pierde"
  1 571 m por esa mezcla.
- **El exceso de proyección es la sombra binaria (+31 % a 5°, +73 % a 30°) y la
  aleta cobrada como cono (+0,5 m² de frente).** Corregir solo la sombra, con el
  mismo coeficiente 0,5, recupera 5 580 m de apogeo.

## Procedencia de las mediciones

El vuelo es el de `BalanceMarginTests.VolaLaPilaMinima` (misma nave, mismo
piloto, mismo `DryAngle`, paso de 0,1 s, `AngularVelocity = 0`). El trabajo del
arrastre se integra en un banco temporal fuera del repositorio con la misma
entrada que `FlightSimulator.StepOnce` (`FlightSimulator.cs:519-534`):
`density = CurrentBody.AtmosphericDensity(AltitudeAboveSeaLevel)`,
`airVelocity = Velocity − AtmosphereVelocity`, `flowAxisLocal` rotado al marco
local y `DragModel.Compute(airVelocity, density, FrontalArea(flowAxisLocal))`.
Los cuatro contrafactuales (sin arrastre, área 0,25·ancho², 401 y unión
geométrica) son copias del núcleo en el directorio temporal, no cambios en el
repositorio.
