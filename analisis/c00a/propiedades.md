# C00-A · Propiedades físicas y oráculos independientes

Reglas físicas **desde especificación**, no desde el algoritmo. La diferencia
importa: si el valor esperado se copia de la salida del código, la prueba no
puede detectar un error de ese código. `PRUEBAS.md:40-41` ya lo exige —«valores
esperados calculados a mano o con la fórmula analítica, nunca copiados de la
salida del propio código»— y `OrbitalPropertyTests.cs:30-33` lo aplica: el
generador de estados reescribe las fórmulas de la cónica «si el generador
reutilizara `KeplerSolver`, un error de propagación entraría también por la
entrada y la propiedad lo heredaría en lugar de detectarlo».

Este documento fija el **oráculo** de cada regla. Una fila sin oráculo
independiente no cuenta como propiedad.

---

## 1. Qué significa «correcto» en este producto

El simulador es un **modelo simplificado** y su corrección se mide contra el
modelo declarado, no contra la física real. Confundir las dos cosas produce
pruebas que fallan por la simplificación y no por un defecto.

| aspecto | modelo declarado | física real | consecuencia para el oráculo |
| --- | --- | --- | --- |
| Espacio | 2D plano, cuerpo central puntual | 3D | no se prueban inclinaciones ni precesión; no hay `J2` ni terceros cuerpos |
| Integración | Euler semi-implícito, paso ≤ 0.05 s | integradores simplécticos de orden alto | la energía **no** se conserva exacta: la propiedad es una **cota** que depende de `dt`, no una igualdad |
| Arrastre | `F = 1.5·A·v²·ρ` contra la velocidad | `½·ρ·v²·Cd·A` con `Cd` variable | el oráculo es la **forma** (cuadrática, opuesta a `v`, nula en vacío) y la terminal analítica, no el coeficiente |
| Atmósfera | exponencial que llega a cero en `H` | exponencial con cola y capas | el oráculo es el **borde exacto** y la monotonía |
| Calor | una exponencial de calentamiento y dos de enfriamiento | convección, radiación, ablación | el oráculo es la **no duplicación** y la monotonía del signo |
| Gravedad | `g = μ/r²` con `μ = g₀·R²` | campo multipolar | el oráculo es la ley del cuadrado inverso y el valor en la superficie |
| Colisión | impulso con restitución constante | deformación, fricción, rotura | el oráculo es la **conservación del momento total** |
| Rieles | cónica kepleriana exacta | perturbada | acá sí hay una solución **exacta** y el oráculo puede ser una igualdad |

La única familia donde el modelo coincide con la física exacta es la
propagación kepleriana sin fuerzas: por eso es la que admite tolerancias de
`1e-12` y las demás no.

---

## 2. Unidades y conversión

Declaradas en `AGENTS.md:67-70` y sostenidas en el código.

| magnitud | unidad | símbolo | conversión declarada | dónde |
| --- | --- | --- | --- | --- |
| longitud | metro | m | — | — |
| masa | tonelada | t | — | — |
| empuje | tonelada-fuerza | tf | `F[kN] = empuje[tf] × 9.8` | `Parts/PartDefinition.cs:28` |
| ISP | segundo | s | `v_escape = ISP × 9.8` | `Parts/Vessel.cs:252` |
| gravedad | m/s² | — | `μ = g₀·R²` | `World/CelestialBody.cs:90` |
| μ | m³/s² | — | `μ = g₀·R²` | ídem |
| ángulo | radián | rad | normalizado a `(-π, π]` | `Numerics/MathUtil.cs:24` |
| tiempo | segundo | s | — | — |

### P-01 · Coherencia dimensional de empuje, masa y aceleración

**Enunciado.** Con masa en toneladas y fuerza en kilonewton, la aceleración en
m/s² sale de `F[kN] / m[t]` sin factor 1000.

**Oráculo independiente.** Análisis dimensional desde el SI: `1 tf = 9.8 kN =
9800 N`; `1 t = 1000 kg`; por lo tanto `9800 N / 1000 kg = 9.8 m/s²`. Para el
caso general, `kN/t = 1000 N / 1000 kg = 1 m/s²`, así que el cociente **es** la
aceleración. Se comprueba con un caso numérico: una pieza de 225 tf sobre una
nave de 10 t debe dar 220.5 m/s², no 220 500.

**Prueba existente.** `CatalogoAlVueloTests` (4 casos) verifica que el empuje
del catálogo llega al vuelo, pero **no** la escala de la conversión.

**Hueco.** `game/Scripts/Editor.cs:1463` calcula un Δv esperado con
`225.0 * 9.8 * ln(10.0/2.0)`, es decir, con los tres números a mano en lugar de
leer el catálogo y `MathUtil.G0`. Es el patrón que la propiedad debería
reemplazar.

**Tolerancia.** Exacta en la cuenta; `1e-9` relativa al comparar contra la
simulación.

---

## 3. Sistemas de referencia

Hay cuatro y una corrección mal aplicada entre ellos es el defecto más caro
posible, porque el vuelo «casi» funciona.

| marco | qué mide | dueño | nota |
| --- | --- | --- | --- |
| **cuerpo-céntrico inercial** | posición y velocidad relativas al cuerpo central, sin girar con él | `Orbital/ConicOrbit.cs:9` (`OrbitalState`) | es el marco del vuelo y del guardado |
| **superficie (co-rotante)** | velocidad del suelo y del aire que lo acompaña | `Physics/CoRotation.cs:28` | `v = ω × r`, con `ω = 2π/T_rot` |
| **aire relativo** | velocidad de la nave respecto del aire | `Physics/CoRotation.cs:45` | `v_rel = v − v_suelo`; es el marco del arrastre y del paracaídas |
| **local** | `up = r̂`, `right = up⊥` | `Physics/FlightSimulator.cs:348-349` | es el marco del HUD y del empuje del piloto |

### P-02 · Co-rotación: la velocidad del suelo es `ω × r`

**Enunciado.** En un cuerpo que gira con período `T`, un punto solidario a la
superficie tiene velocidad `2πR/T` en el ecuador y cero en un cuerpo sin
rotación. Un período negativo invierte el sentido.

**Oráculo independiente.** `v = 2πR/T` para el ecuador, calculado con los datos
del cuerpo; para un punto cualquiera, la componente tangencial debe ser
`ω·r` y la radial exactamente cero.

**Prueba existente.** `CoRotationTests` (5 casos): el ecuador de la Tierra da
45.8105295417 m/s y un cuerpo sin rotación da cero exacto.

**Hueco.** Al cierre de C12 era una de las dos suites sin auditoría de mutación
(`ESTADO.md:84`); hoy `CoRotationTests` sí la tiene. Medido el 1/12/2026 con
`pwsh tools/cobertura-mutacion.ps1` (ítem 586): `suites con auditoria: 129 / 136`,
`suites sin auditoria: 7`, y las siete son `Fuzz*`. Queda el otro hueco: la
propiedad no cubre latitudes intermedias ni períodos negativos como dominio
generado.

**Tolerancia.** `1e-9` relativa (el literal de la prueba tiene 10 cifras).

### P-03 · El arrastre se mide en el marco del aire

**Enunciado.** Una nave quieta sobre un cuerpo que gira ya tiene velocidad
relativa al aire; el arrastre y el despliegue del paracaídas usan ese marco y no
el inercial.

**Oráculo independiente.** Con `v_inercial = v_suelo` la fuerza de arrastre debe
ser exactamente cero; con `v_inercial = v_suelo + Δ` debe valer la del caso
`Δ` sobre un cuerpo sin rotación. Es una **invariancia de traslación** del marco.

**Prueba existente.** `CoRotationTests` («una nave que acompaña el suelo no
siente aire lateral»).

**Hueco.** No se afirma como propiedad sobre el dominio de velocidades.

---

## 4. Tolerancias

No son un gusto: cada una sale de una cota analítica. Las que ya están
derivadas en el repositorio son el modelo a seguir.

| propiedad | tolerancia | de dónde sale | archivo |
| --- | --- | --- | --- |
| energía específica orbital | `1e-8` J/kg | cota analítica del peor caso del dominio `2.3e-8`; error medido `1.4e-9` | `OrbitalPropertyTests.cs:49-54` |
| energía específica de vuelo | `5·T·dt·μ²/rp⁴` = 2.43 J/kg | fórmula escrita, no el número cocinado; la energía del dominio llega a `3.9e4` J/kg | `FlightPropertyTests.cs:111-119` |
| crecimiento del paso | cociente ≤ 3.0 | con el paso documentado el cociente es 1.000, con el doble 2.000, con el tope mutado a 0.5 s es 9.995 | `FlightPropertyTests.cs:84-100` |
| ángulo de una base guardada | `1e-6` | resolución de la serialización | `BaseSaveTests` |
| inercia mínima | `1e-6` | piso para que un cuerpo sin masa no divida por cero | `Vessel.cs:538` |
| residuo de Kepler | `1e-12` (propuesto) | precisión de `double` sobre la iteración | **hueco**, ver P-09 |

Regla: **una tolerancia sin fórmula es una tolerancia sin oráculo.** Si el
número no se puede derivar, la propiedad está mal elegida.

---

## 5. Pasos de tiempo

| hecho | valor | archivo |
| --- | --- | --- |
| paso máximo de física | `0.05` s | `Physics/FlightSimulator.cs:82` |
| subdivisión | `dt = min(remaining, MaxPhysicsStep)` | `:512-515` |
| escalera de física | 1×, 2×, 3×, 5× | `TimeWarpController.cs:16` |
| escalera de rieles | 1, 5, 25, 100, 500, 2500, … | `:101-110` |
| tope de rieles | 10 escalones sobre el último de física | `:89-96` |
| paso de fotograma para no pasarse de un objetivo | `0.1` s por defecto | `:119-135` |
| terreno | tramo angular de `0.05` rad | `World/SolarSystem.cs:20` |

### P-04 · El resultado no depende de cómo se parte el tiempo

**Enunciado.** Avanzar `T` segundos en una llamada y avanzar `T` en `n`
llamadas iguales deben dar el mismo estado, dentro de la cota de `dt`.

**Oráculo independiente.** La comparación es **entre dos corridas del propio
simulador**, no contra un valor copiado: la de referencia usa el paso
documentado y la otra pide tramos más largos. El cociente de las energías mide
directamente si el paso real creció. Es el diseño de
`FlightPropertyTests.cs:70-100`, y es la única forma barata de vigilar el paso.

**Hueco medido.** 39 llamadas leen `FlightSimulator.MaxPhysicsStep` para decidir
qué pedir (29 en 6 suites de prueba, 10 en 4 archivos de escena). Una mutación
del paso de 0.05 a 0.5 no las hace caer: pasan el valor mutado y el resultado se
adapta. Sólo `FlightPropertyTests` se salvó fijando el paso como literal
(`:63`). Ver R13 de la matriz.

---

## 6. Conservación

| magnitud | se conserva | cuándo | tolerancia |
| --- | --- | --- | --- |
| energía específica `ε = v²/2 − μ/r` | **acotada**, no exacta | órbita sin empuje, sin arrastre, sin calor | cota que crece con `dt` (P-05) |
| momento angular específico `h = r × v` | **exacta** en rieles; acotada en física | sin fuerzas transversales | `1e-12` relativa en rieles |
| momento lineal total `Σ m·v` | **exacta** en colisión | choque entre dos naves | `1e-9` relativa |
| masa total | **exacta** en trasvase | `DockedTransfer.Move`, `BaseRules.Refuel` | `1e-12` |
| combustible | **monótona no creciente** | consumo, salvo reabastecimiento | exacta |
| energía térmica | **no** se conserva | hay sumidero radiativo declarado | — |

### P-05 · Energía específica acotada en vuelo sin fuerzas

**Enunciado.** En una órbita sin empuje, sin arrastre y sin calor, la energía
específica varía menos que `5·T·dt·μ²/rp⁴` a lo largo de `T` segundos.

**Oráculo independiente.** `ε = v²/2 − μ/r` calculada en la prueba con la
fórmula, no leída del simulador. La cota sale de la suma de los errores de
truncamiento de Euler semi-implícito sobre `T/dt` pasos.

**Prueba existente.** `FlightPropertyTests` (2 casos, 20 muestras de 200 pasos,
semilla literal `20261130`). Dominio: Luna, `rp ∈ [1.2R, 2.0R]`,
`e ∈ [0.2, 0.6)`.

**Hueco.** El dominio no incluye excentricidades altas ni cuerpos con
atmósfera.

### P-06 · El momento angular específico se conserva en rieles

**Enunciado.** En propagación kepleriana `h = r × v` es constante.

**Oráculo independiente.** Producto vectorial calculado en la prueba sobre
`PositionAt(t)` y `VelocityAt(t)`.

**Prueba existente.** **Ninguna.** `OrbitalPropertyTests` afirma energía, no
momento angular.

**Hueco.** Es la propiedad más barata del inventario: una línea por muestra,
sobre un dominio que ya existe. R03 de la matriz.

### P-07 · El momento lineal total se conserva en un choque

**Enunciado.** `Σ mᵢ·vᵢ` antes y después del contacto es igual.

**Oráculo independiente.** Suma calculada en la prueba.

**Prueba existente.** `VesselCollisionTests.DosNavesQueSeCruzan_ConservanElMomentoTotal`,
auditada con **diente corto**: «Muerde contra la conservación del momento; **no
fija** la restitución» (`analisis/PRUEBAS-DIENTES-AGUA.md:48`).

**Hueco.** La restitución no tiene valor independiente afirmado.

### P-08 · El trasvase conserva la masa total

**Enunciado.** Mover combustible entre dos naves no crea ni destruye masa, y la
capacidad del destino no se supera.

**Oráculo independiente.** `m₁ + m₂` antes y después; el hueco disponible del
destino como cota.

**Prueba existente.** `DockedTransferTests` (7), `BaseServeTests` (12:
«se piden 1.0 t y entran 0.1 t»).

**Hueco.** No se afirma como propiedad sobre capacidades y pedidos aleatorios.

---

## 7. Leyes del modelo, con su oráculo

### P-09 · Ecuación de Kepler: residuo, no energía

**Enunciado.** Para una órbita elíptica, la anomalía excéntrica `E` que devuelve
el propagador satisface `M = E − e·sin(E)` con residuo menor a `1e-12`.

**Oráculo independiente.** Se calcula `M` desde el tiempo con
`M = n·(t − t₀)` con `n = √(μ/a³)`, y se evalúa el residuo **fuera** del
solucionador. Es el único oráculo que mide directamente la ecuación que el
solucionador resuelve; la energía sólo dice que la órbita es plausible.

**Prueba existente.** `OrbitalTests`, `BandaParabolicaTests`,
`OrbitalPropertyTests` (energía y no-NaN).

**Hueco.** Ninguna prueba mide el residuo. R02 de la matriz, P1.

### P-10 · Ley del cuadrado inverso

**Enunciado.** `|g(r)| = μ/r²` con `μ = g₀·R²`, apuntando al centro, y
`|g(R)| = g₀`.

**Oráculo independiente.** Derivada numérica del potencial `Φ = −μ/r`
(`g = −dΦ/dr`), o simplemente el cociente `g(r₁)/g(r₂) = (r₂/r₁)²`, que no
necesita ningún valor del código.

**Prueba existente.** `WorldTests.Gravedad_SigueLaLeyDelCuadradoInverso`,
citada sólo en prosa (`analisis/AUDITORIAS-POR-MUTACION.md:133`).

**Hueco.** No hay propiedad sobre los 40 cuerpos del sistema por defecto, ni
sobre `r → 0` (el código devuelve cero por debajo de `1e-12` de `r²`).

### P-11 · Atmósfera: borde exacto y monotonía

**Enunciado.** `ρ(0) = ρ₀·(1 − e^{−c})`, `ρ(H) = 0` exacto, `ρ` decreciente en
`[0, H]`, `ρ = 0` fuera.

**Oráculo independiente.** Evaluación de la forma cerrada en los extremos y
signo de la diferencia `ρ(h+δ) − ρ(h)` para `δ` pequeño; la monotonía no
necesita la derivada.

**Prueba existente.** `WorldTests.AtmosferaTerrestre_DecaeYSeAnulaEnElBorde`.

**Hueco.** No se aplica a todos los cuerpos que declaran atmósfera ni se afirma
la monotonía.

### P-12 · Arrastre: forma cuadrática y terminal analítica

**Enunciado.** `F ∝ v²`, opuesta a `v`, nula con `v = 0` o `ρ = 0`; la velocidad
terminal es `v_t = √(m·g / (1.5·A·ρ))`.

**Oráculo independiente.** La terminal se obtiene igualando `m·g` a la fuerza de
arrastre y despejando: es álgebra, no una lectura del código. La forma
cuadrática se comprueba con el cociente `F(2v)/F(v) = 4`.

**Prueba existente.** `DragModelTests` (4; 2 auditadas): la terminal coincide
con la integrada y el descenso con 4 t y campana de 6 m² es 5.6 m/s.

**Hueco.** El cociente `F(2v)/F(v)` no se afirma; una mutación del exponente a
`v^1.9` pasaría con tolerancia amplia.

### P-13 · Calor: exponentes declarados y no duplicación

**Enunciado.** El calentamiento escala con `v^1.85·ρ^2.2`
(`ThermalModel.cs:40`, `:46`), empieza a los 250 m/s (`:81`), y en el aire el
enfriamiento **no** se cuenta dos veces (la rama de vacío corre después del
bloque atmosférico y exige densidad cero).

**Oráculo independiente.** Regresión log-log: `ln(rate)` contra `ln(v)` debe dar
pendiente 1.85 y contra `ln(ρ)` pendiente 2.2. Es una propiedad de la forma, no
del valor.

**Prueba existente.** `ThermalTests` (29 casos; 573 líneas) y la prueba de no
duplicación `EnLaAtmosfera_ElEnfriamientoNoSeCuentaDosVeces`.

**Hueco.** Las pendientes no se miden; una mutación de `1.85` a `1.9` puede
pasar todos los casos cocinados.

### P-14 · Tsiolkovsky y el orden del integrador

**Enunciado.** `Δv = ISP·g₀·ln(m₀/m₁)`; con `ISP` o masa seca nulos, `Δv = 0`.
El integrador es **semi-implícito**: primero la velocidad, después la posición
con la velocidad nueva.

**Oráculo independiente.** El Δv se compara con la integral numérica de
`a(t) = F/m(t)` con `m(t) = m₀ − ṁ·t`, que es una cuenta distinta. El orden del
integrador se distingue por la deriva de energía: el explícito gana energía y el
semi-implícito la pierde, con signo distinto y magnitud medible.

**Prueba existente.** `VesselTests.DeltaV_SigueLaEcuacionDelCohete` (auditada
como «SIGUIÓ VERDE» en `analisis/PRUEBAS-DIENTES-MATEMATICA.md:21`).

**Hueco.** El orden del integrador no se afirma en ninguna prueba. R12, P0.

### P-15 · Inercia: teorema de ejes paralelos

**Enunciado.** Para un conjunto de placas rectangulares,
`I = Σ [mᵢ(wᵢ²+hᵢ²)/12 + mᵢ·dᵢ²]` respecto del centro de masa, y `I > 0`.

**Oráculo independiente.** Integración numérica de `∫ r² dm` sobre el área de
cada placa, discretizada; y la cota `I ≥ I_cm` al trasladar el eje. La fórmula
de la placa se deriva de `∫∫(x²+y²) dx dy` sobre `[−w/2, w/2]×[−h/2, h/2]`.

**Prueba existente.** `VesselTests.Inercia_EsPositivaYAumentaConLaDistancia`
(auditada como «diente corto» en `analisis/PRUEBAS-DIENTES-FISICA-2.md:99`).

**Hueco.** La fórmula está **duplicada** en `FlightSimulator.cs:1228` y ninguna
prueba ata las dos copias. R07 y R41.

### P-16 · Guardar y cargar preserva el estado pertinente

**Enunciado.** El estado observable —posición, velocidad, ángulo, velocidad
angular, masa, combustible por pieza, modo de vuelo, tiempo, cuerpo central,
anclaje, tripulación— es el mismo antes y después del viaje por el archivo.

**Oráculo independiente.** Se comparan **campos observables** elegidos por la
prueba desde la especificación del formato, no el texto del JSON. Comparar el
texto hace que la prueba pase cuando el formato cambia y falle cuando cambia el
orden de las claves, sin decir nada del estado.

**Prueba existente.** `PersistenceTests`, `FleetSaveTests` (15),
`SaveAllPartsTests`, `IntegritySaveTests`, `ResourceSaveTests`,
`BalloonSaveTests`, `BaseSaveTests`, `PartStateSaveTests`, `EscalaPersistidaTests` (19).

**Hueco.** No hay una tabla de campos obligatorios por archivo y versión: cada
prueba cubre el campo que su unidad agregó. R44.

---

## 8. Límites de validez

Una regla sin límite declarado no se puede auditar: cualquier entrada «rara»
parece un defecto.

| regla | límite declarado | qué pasa fuera | archivo |
| --- | --- | --- | --- |
| cónica | `abs(e − 1) < 1e-9` se rechaza (banda parabólica) | `TryCreate` devuelve `null` | `BandaParabolicaTests`; `ConicOrbit.TryCreate:129` |
| gravedad | `r² < 1e-12` devuelve cero | evita la singularidad | `CelestialBody.cs:202` |
| atmósfera | `0 ≤ h ≤ H` | densidad cero | `CelestialBody.cs:66-75` |
| arrastre | `v < 0.01` o `ρ ≤ 0` no hay fuerza | fuerza cero | `DragModel.cs:86` |
| calor | `v < 250` m/s no calienta | sin calentamiento | `ThermalModel.cs:81` |
| warp | dentro de la atmósfera o bajo el radio de corte, sólo física | vuelve a física y resetea | `FlightSimulator.cs:446-465` |
| paracaídas | atmósfera suficiente, `3 ≤ v ≤ 250` m/s, nave no destruida ni apoyada | rechazo con motivo | `ParachuteRules` |
| inercia | piso `1e-6` | evita división por cero | `Vessel.cs:538` |
| escombros | tope de 32 | se descartan los más viejos | `FlightSimulator.cs:89` |
| cache de terreno | 64 tramos | LRU | `TerrainChunks.cs:250` |
| bitácora | 600 muestras, 1 por segundo | poda por antigüedad | `TelemetryRecorder.cs:59` |
| paso | 0.05 s máximo | subdivisión | `FlightSimulator.cs:82` |

### P-17 · Los umbrales son bordes, no promedios

**Enunciado.** Para cada umbral declarado, el valor por debajo se rechaza y el
valor por encima se acepta, con `±ε` explícito.

**Oráculo independiente.** El umbral escrito en la especificación, no leído de
la constante del código (si la prueba lee la constante, una mutación la mueve a
los dos lados y el verde se mantiene: es el «diente corto» del ítem 270).

**Prueba existente.** `BandaParabolicaTests` («el piso de la banda rechaza justo
por debajo y acepta justo por encima»), `ParachuteTests` (250 m/s),
`DifficultyTests` (recorte de ajustes).

**Hueco.** El paracaídas tiene tres filas flojas históricas sobre el mismo
umbral (`analisis/PRUEBAS-DIENTES-AGUA.md:49`, `:66` y `:67`).

### P-18 · Un rechazo no muta el estado

**Enunciado.** Toda operación rechazada —anclar, reparar, reabastecer, abortar,
comprar, cargar— deja el estado exactamente como estaba.

**Oráculo independiente.** Se toma una foto de los observables antes, se intenta
la operación, se comprueba el rechazo con su motivo exacto y se compara la foto.

**Prueba existente.** Es el patrón más repetido del proyecto: `BaseAnchorTests`,
`BaseRepairTests`, `CareerTests` («comprar sin fondos, dos veces o una pieza
bloqueada se rechaza sin cambiar nada»), `AbortTests`, `ActivationZoneTests`.

**Hueco.** No está enunciado como propiedad única; se repite por suite, y por
eso 683 pruebas siguen sin mutante observado.

---

## 9. Cómo se escribe una propiedad nueva

Las cinco reglas que ya usan `OrbitalPropertyTests` y `FlightPropertyTests`, y
que cualquier propiedad de C14 debe cumplir:

1. **Generador independiente.** El estado de entrada se construye con las
   fórmulas de libro dentro del archivo de prueba, nunca con el código bajo
   prueba (`OrbitalPropertyTests.cs:30-33`).
2. **Semilla literal y dominio acotado.** La semilla es una constante
   (`20261129`, `20261130`); el dominio se declara en el comentario con sus
   cotas y el motivo de cada cota (`FlightPropertyTests.cs:16-29`).
3. **Los dos lados se ejercitan.** Si todo se acepta o todo se rechaza, la
   propiedad no dice nada: `Assert.True(created > Samples/2)` y
   `Assert.True(rejected > 0)` (`OrbitalPropertyTests.cs:113-116`).
4. **Tolerancia con fórmula.** El número sale de una cota analítica escrita en
   el comentario (`OrbitalPropertyTests.cs:49-54`).
5. **El rojo se reproduce.** El mensaje de fallo nombra el número de muestra y
   el estado, para que un rojo se pueda repetir sin adivinar
   (`OrbitalPropertyTests.cs:105`).

Escala de muestras, del plan: 100 por propiedad en la corrida habitual, 1000 o
más en la corrida extensa, ajustando después de medir.

---

## 10. Resumen: qué propiedad falta

| # | propiedad | prioridad | tarea | matriz |
| --- | --- | --- | --- | --- |
| P-02 | co-rotación en latitudes y períodos negativos | P1 | T-C14-01 | R01 |
| P-06 | momento angular específico constante | P1 | T-C14-03 | R03 |
| P-09 | residuo de la ecuación de Kepler | P1 | T-C14-02 | R02 |
| P-10 | cuadrado inverso sobre los 40 cuerpos | P1 | T-C14-04 | R04 |
| P-11 | monotonía y borde de la atmósfera | P1 | T-C14-05 | R05 |
| P-12 | cociente cuadrático del arrastre | P1 | T-C14-10 | R14 |
| P-13 | pendientes `v^1.85·ρ^2.2` | P1 | T-C14-11 | R15 |
| P-14 | orden del integrador | P0 | T-C14-09 | R12 |
| P-15 | inercia contra integral numérica | P0 | T-C14-06 | R07 |
| P-16 | round-trip por campos observables | P0 | T-C14-20 | R19, R44 |
| P-17 | bordes de cada umbral | P1 | T-C14-07 | R09 |
| P-18 | rechazo sin mutación, como propiedad única | P1 | T-C14-08 | R11 |
