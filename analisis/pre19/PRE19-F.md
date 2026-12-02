# PRE19-F · Inventario de física y oráculos (ítem 616)

Unidad de solo lectura. No se ejecutó ninguna escena Godot, no se compiló y no se
modificó código, pruebas ni documentos. Todo lo que sigue se leyó del árbol
`<repo>-worktrees\ors-pre19-f`. Cada cifra lleva su `archivo:línea`.

Fuentes de contexto leídas: `analisis/CONTRATO-HANDOFF.md`,
`analisis/c00a/propiedades.md`, `analisis/c00a/matriz-riesgos.csv`,
`analisis/C18QUATER-VALIDACION.md`, `analisis/AERO-TERMICA.md`,

---

## 1. Modelos físicos reales

Unidades del dominio: longitud m, masa t, empuje tf, ISP s, ángulo rad, tiempo s
(`AGENTS.md:67-70`). `MathUtil.G0 = 9.8` (`Numerics/MathUtil.cs:13`).

| # | modelo | dónde | fórmula que ejecuta el código | unidades | límite de validez | tolerancia de prueba y de dónde sale |
| --- | --- | --- | --- | --- | --- | --- |
| M-01 | gravedad | `World/CelestialBody.cs:90` μ = g₀·R²; `:196` `Mass/r²`; `:202-211` vector | `g = −μ·r̂/r²` | m/s², μ en m³/s² | `r² < 1e-12` → vector cero (`:205-208`); `GravityAtRadius` **no** tiene esa guarda (`:196`) | 1e-12 relativa en cociente y en magnitud, «no tiene más error que el redondeo» (`PropertyGravityTests.cs:22`, `:30`) |
| M-02 | lector único de gravedad | `Physics/FlightSimulator.cs:408-420`; `:438-439` | aplica `SandboxOptions.NoGravity` salvo en órbita (`:414-417`) | — | el contacto con el suelo **no** lo aplica y lo dice (`:432-436`, R18) | ninguna prueba combina EVA con `NoGravity` (matriz R18) |
| M-03 | atmósfera | `World/CelestialBody.cs:66-75`; `:218`; parámetros de la Tierra en `World/DefaultSolarSystem.cs:166` | `ρ(h) = (e^{−c·h/H} − e^{−c})·ρ₀`, 0 si `h<0`, `h>H` o `H≤0` | m, ρ₀ = 0.005 en la Tierra | `0 ≤ h ≤ H`; `UpperAtmosphere` (0.333) y `ShockwaveIntensity` están declarados **sin efecto** (`:35-57`) | 1e-12 relativa al valor en la superficie y borde exacto con `Assert.Equal(0.0, …)` (`PropertyAtmosphereTests.cs:28`, `:65-75`) |
| M-04 | arrastre | `Physics/DragModel.cs:33`, `:92-93`, `:86`, `:151` | `F = 1.5·A·v²·ρ` opuesta a `v`; `A = A_casco + A_p·27.78·mult` | m², m/s | `v < 0.01` m/s o `ρ ≤ 0` → fuerza cero (`:86`); en vuelo se llama con `ρ>0` y `|v|>0.1` (`FlightSimulator.cs:661`) | 1e-12 algebraica (`PropertyAeroTests.cs:58`); terminal de 4 t y 6 m² = 5.6 m/s contra `√(4·9.8/(250·0.005))` (`:180-181`) |
| M-05 | área frontal | `Parts/Vessel.cs:336` coeficiente 0.5; `:362-363`; `ThermalModel.cs:166-184` | `0.5 ·` unión de las siluetas de rejilla proyectadas de costado al flujo | m | sin polígonos por pieza; cada pieza aporta su rectángulo (`Vessel.cs:351-356`) | 1e-12 en la igualdad algebraica del área (`PropertyAeroTests.cs:107`) |
| M-06 | calor de equilibrio | `Physics/ThermalModel.cs:40`, `:46`, `:52`, `:59`, `:66`, `:81`, `:87`, `:93`, `:99`, `:313-368` | `T = v^1.85·ρ^{1/2.2}/1.47 − 500·(0.2+bonus)`, techo `(v−v_min)·6`, suavizado `2000+(T−2000)/1.5` | °C sobre ambiente, m/s, s | `ρ>0` y `v>0` (`:319`); `v_min = 250·mult` (`:340`, `:81`); ascenso resta hasta `0.5·v` de velocidad efectiva (`:333-336`) | pendientes medidas por regresión log-log con literales de la especificación, 1e-8 absoluta (`PropertyThermalTests.cs:38-75`) |
| M-07 | calor: absorción y disipación | `ThermalModel.cs:291-300` `0.02·(1+log₁₀(L+1))`; `:389-419` acumula; `:422-424` exponencial con `CoolingTau = 30` (`:116`) + `10+1 %·T` (`:124-130`); vacío `:465-483` | calentar acumula `0.02(1+log₁₀(L+1))·g(ΔT)·dt` con `g(ΔT)=ΔT` hasta 1000 y `ΔT²/1000` encima (`:402-404`); enfriar es exponencial **más** el término de la referencia | °C, m de contorno | `dt>0`; piso de 1 °C → ambiente (`:435`, `:483`); sin doble conteo: la rama de vacío exige `ρ=0` (`FlightSimulator.cs:715-724`) | no hay oráculo de valor: sólo la pendiente y la no duplicación (`PropertyThermalTests.cs:75`; `ThermalTests.EnLaAtmosfera_ElEnfriamientoNoSeCuentaDosVeces`) |
| M-08 | propulsión: Tsiolkovsky e ISP | `Parts/Vessel.cs:314-326`; `:268-290`; `PartDefinition.cs:166` `MaxMassFlow = Thrust/Isp`; `:310-311` TWR | `Δv = ISP_eff·9.8·ln(m₀/m₁)`; `ISP_eff = Σempuje/Σflujo` (media armónica ponderada por empuje) | tf, t, s; flujo en tf/s | `Isp ≤ 0`, `FuelMass ≤ 0` o `DryMass ≤ 0` → `Δv = 0` (`:319-322`); sólo etapa activa y combustible alcanzable (`:232-260`, `:299-307`) | Δv contra integral de Simpson de `F/m(t)`, 1e-9 relativa (`PropertyIntegratorTests.cs:283`); **parcial**, ver §2 |
| M-09 | inercia | `Parts/Vessel.cs:570-626`; tope `:140` `MaxInertia = 1e307`; piso `:625` `1e-6` | `I = Σ[m(w²+h²)/12 + m·d²]` respecto del centro de masa | t·m² | piso 1e-6 y tope 1e307 por representación (`:117-140`) | `2/N² = 1.4e-4` relativa con `N = 120`, contra integración numérica (`PropertyInertiaTests.cs:51`, `:62`, `:42`) |
| M-10 | inercia duplicada | `Physics/FlightSimulator.cs:1236-1249` (`PartInertia`) | la misma `m(w²+h²)/12`, ahora con piso 1e-6 | t·m² | — | ninguna prueba ata las dos copias (matriz R07 y R41) |
| M-11 | colisión nave–nave | `Physics/VesselCollision.cs:109-148`; detección `:177-256`; SAT `:311-361`; `ContactSlop = 1e-9` (`:38`) | impulso perfectamente inelástico (`e = 0`, `:130-139`) + corrección de posición ponderada por masa inversa (`:143-145`) | t, m/s, m | sólo ambas en `FlightMode.Physics` y **mismo cuerpo central** (`:155-170`) | 1e-9 relativa en velocidades y 1e-12 en la restitución (`PropertyCollisionTests.cs:44`, `:224`); penetración 1e-9 absoluta (`:190`) |
| M-12 | contacto con terreno y agua | `Physics/FlightSimulator.cs:794-857` | mide `impactSpeed` relativo a la **superficie** (`:803`, co-rotación), umbral `CrashSpeed·mult_agua` (`:814`), catástrofe `> 4×` (`:818`), daño `0.7·ratio²` (`:103`, `:1164`), aterrizaje anula la velocidad (`:851-854`) | m/s | `Sandbox.UnbreakableParts` corta las tres formas de pérdida (`:811`) | ninguna prueba de restitución: el modelo es inelástico por construcción, no por constante |
| M-13 | acoplamiento | `Physics/DockingRules.cs:49`, `:52`, `:55`, `:74-137`; fusión en `Physics/VesselMerge.cs:20-60` | puertos ≤ 2 m, `|Δv| ≤ 2` m/s, ejes a ≤ 10°, y fusión sin solapamiento de rejilla (`VesselMerge.cs:44-60`) | m, m/s, rad | hace falta un puerto en cada nave (`:111-115`); no compara cuerpo central | 16 casos cocinados; **sin** propiedad |
| M-14 | trasvase | `Physics/DockedTransfer.cs:77-139`; recálculo `:135-136`; rechazo único `:127-130` | elige tanque de origen con recurso y de destino con hueco, mueve `min(pedido, disponible, hueco)`, recalcula masa | t | no valida atraque ni distancia (`:73-75`): la guarda es del llamador | 1e-12 relativa en la masa total y capacidad como cota (`PropertyTransferTests.cs:79-84`) — **pero sobre `TransferBetweenTanks`**, ver §2 |
| M-15 | anillos de gravedad | `Physics/ArtificialGravity.cs:70-83`, `:99-120`, `:44`, `:52`, `:424-425` | `ω = √(g/r)`; `a = ω²·d` hacia afuera para `0 < d ≤ r` | rad/s, m/s² | `d = 0` o `d > r` → cero (`:114-117`); nave viva y batería (`:137-147`); rampa `ω_obj/2 s` (`:44`) | `Assert.Equal(…, 9)` decimales en `ArtificialGravityTests.cs:185`, `:193`, `:215`; sin propiedad |
| M-16 | marea / gradiente gravitatorio | **no existe** | la nave y los escombros reciben **una** muestra de gravedad por paso (`FlightSimulator.cs:610`, `:1260`), sin `∇g` entre piezas | — | — | — |
| M-17 | rotación del cuerpo y co-rotación | `CelestialBody.cs:273-281`; `Physics/CoRotation.cs:28-37`, `:45-46` | `θ(t) = norm(θ₀ + 2π·t/T)`; `v_suelo = ω × r` con `ω = 2π/T`; `v_aire = v − v_suelo` | rad, s, m/s | `T = 0` deja el ángulo fijo; `T < 0` invierte el sentido (`:275-280`) | ángulo girado `≤ ArcStep³/3 = 3.3e-7` y radio `≤ ArcStep²/2 = 5e-5` con `ArcStep = 0.01` (`PropertyCoRotationTests.cs:40`, `:106`, `:110`); literal 45.8105295417 m/s en el ecuador de la Tierra (`propiedades.md:102`) |
| M-18 | rieles y solución kepleriana | `Orbital/ConicOrbit.cs:52` banda 1e-9; `:129-137`; `Orbital/KeplerSolver.cs:12`, `:14`, `:119-132` | cónica exacta; `M = E − e·sin E` elíptica, `M = e·sinh H − H` hiperbólica | rad, s | `|e−1| < 1e-9` se rechaza (`ConicOrbit.cs:52`, `:164-166`); `r < 1e-9` se rechaza (`:137`); 50 iteraciones y tolerancia de paso 1e-7 (`KeplerSolver.cs:12-14`) | residuo de Kepler 1e-11 (`PropertyOrbitTests.cs:87`), momento angular 1e-12 relativo (`:100`) |
| M-19 | paso de tiempo | `FlightSimulator.cs:82` 0.05 s; `:533`; `TimeWarpController.cs:16`, `:101-110`, `:89-95` | `dt = min(restante, 0.05)`; física 1/2/3/5; rieles 1,5,25,100,500,…; tope `MaxPhysicsIndex + 10` | s | dentro de la atmósfera (`FlightSimulator.cs:465-471`) o bajo el radio de timewarp (`:477-484`) se vuelve a física y se descarta la órbita de rieles | identidad de un paso 1e-12 relativa (`PropertyIntegratorTests.cs:90`); cociente de derivas ≥ 100 (`:54`) |

---

## 2. Oráculos: existe, parcial, falta

Regla aplicada para distinguir **oráculo** de **copia del algoritmo**: el valor
esperado no se obtiene llamando al código bajo prueba ni leyendo su constante, y
la prueba ejercita los dos lados de la regla (aceptar y rechazar). El criterio
está escrito en `analisis/c00a/propiedades.md:1-13` y `:429-450`.

### 2.1 Oráculos independientes que existen

| regla | oráculo | tolerancia | archivo |
| --- | --- | --- | --- |
| cuadrado inverso en los 40 cuerpos (39 `AddPlanet` en `DefaultSolarSystem.cs:164-357` más el Sol de `:149`) | cociente `g(r₁)/g(r₂) = (r₂/r₁)²` y magnitud `μ/r²` con `μ` recalculado | 1e-12 | `PropertyGravityTests.cs:22`, `:30` |
| borde y monotonía de la atmósfera | forma cerrada evaluada en la prueba; borde exacto | 1e-12 | `PropertyAtmosphereTests.cs:65-75`, `:121-146` |
| co-rotación | una vuelta por período medida por avance angular, no reescribiendo `ω×r` | 3.3e-7 rad / 5e-5 rel. | `PropertyCoRotationTests.cs:12-24`, `:106-110` |
| arrastre | `F(2v)/F(v) = 4`, ortogonalidad, terminal despejada del equilibrio `1.5·A·v²·ρ = m·g` | 1e-12 | `PropertyAeroTests.cs:86-111`, `:180-183` |
| calor | regresión log-log con exponentes literales de la especificación, descontando `−100` °C | 1e-8 | `PropertyThermalTests.cs:37-75` |
| inercia | integración numérica de `∫r²dm` sobre el área de cada placa | `2/N²` | `PropertyInertiaTests.cs:19-62`, `:127` |
| orden del integrador | identidad de un paso: `v' = v+a dt`, `r' = r+v dt+a dt²`, distinguible del explícito por `a·dt²` | 1e-12 | `PropertyIntegratorTests.cs:14-20`, `:90` |
| choque | `InelasticOracle` calcula la ley inelástica en la prueba y la restitución vale 0 por literal | 1e-9 / 1e-12 | `PropertyCollisionTests.cs:64`, `:103-118`, `:142-226` |
| masa del trasvase | suma antes/después y capacidad del destino como cota | 1e-12 | `PropertyTransferTests.cs:64-87` |
| umbrales | literales de la especificación, no la constante del código | borde ±1 % | `PropertyLimitsTests.cs:12-44` |
| Kepler y momento angular | residuo `M − (E − e·sin E)` y `h = r×v` calculados fuera del propagador | 1e-11 / 1e-12 | `PropertyOrbitTests.cs:60-100`, `:185`, `:234` |
| rechazo sin mutación | foto de observables antes/después | campo por campo | `PropertyTransferTests.cs:109-114`, `PropertyActivationZoneTests.cs` |

### 2.2 Oráculos parciales (miden, pero comparten un lado con el algoritmo)

1. **Δv (M-08).** La integral toma `EffectiveIsp` y `MassFlow` de la nave
   (`PropertyIntegratorTests.cs:252-264`). Como
   `Δv = ISP·g₀·ln(m₀/m₁)` no depende de `ṁ`, una mutación de `MaxMassFlow`
   (`PartDefinition.cs:166`) no mueve **ninguno** de los dos lados (la integral es
   invariante en el gasto) y una de `EffectiveIsp` (`Vessel.cs:268-290`) mueve los
   dos: el Δv no las distingue. El antecedente del diente corto es
   `VesselTests.DeltaV`, registrado como «SIGUIÓ VERDE»
   (`PRUEBAS-DIENTES-MATEMATICA.md:21`).
2. **Inercia (M-09).** La geometría de entrada son los rectángulos de
   `PartDefinition.Width/Height`, la misma fuente que usa el código; lo que sí es
   independiente es el término de ejes paralelos. Las dos copias (M-09 y M-10)
   no están atadas.
3. **Trasvase (M-14).** `PropertyTransferTests` ejercita
   `Vessel.TransferBetweenTanks` (`PropertyTransferTests.cs:67`), no
   `DockedTransfer.Move` (`DockedTransfer.cs:77`), que es la primitiva que citan
   la matriz R07 y
   masa inter-nave queda con casos cocinados (`DockedTransferTests`, 7) y sin
   propiedad.
4. **Calor (M-06/M-07).** Se mide la **forma** (pendientes) y no el **valor** de
   `Equilibrium` ni la constante de tiempo de la absorción; una mutación de
   `HeatingScale = 1.47` a `1.5` deja las pendientes intactas.
5. **Atmósfera (M-03).** Recorre los cuerpos que declaran atmósfera
   (`PropertyAtmosphereTests.cs:58-75`), pero el borde se mide sólo con
   `Assert.Equal(0.0, …)` sobre el valor ya cero: no hay propiedad sobre el
   comportamiento del arrastre **en** el borde.

### 2.3 Oráculos que faltan

| hueco | qué falta | referencia |
| --- | --- | --- |
| marea / gradiente | no hay modelo ni oráculo; una nave larga no siente diferencia de gravedad entre sus extremos (`FlightSimulator.cs:610`) | §1 M-16 |
| anillo de gravedad | ninguna propiedad sobre `ω²·d = g` en `(g, r)` aleatorios; sólo 18 casos cocinados | `ArtificialGravityTests.cs` |
| acoplamiento | ninguna propiedad sobre la tabla `2 m / 2 m/s / 10°` con los dos lados | `DockingRules.cs:49-55` |
| trasvase inter-nave | ninguna propiedad sobre `DockedTransfer.Move` / `BaseRules.Refuel` | `DockedTransfer.cs:77` |
| cónica de los 40 cuerpos | no se contrasta la `Orbit` de cada cuerpo contra vis-viva ni contra su período | `CelestialBody.cs:131`, `:240-259` |
| cruce de esfera de influencia a rieles | R16 declarado abierto: `RailsSafetyTests` cubre atmósfera, terreno y altura, no el cruce | `C18QUATER-VALIDACION.md:272` |
| flota grande | R21 abierto: `FleetSaveTests` guarda y relee **dos** naves | `C18QUATER-VALIDACION.md:274` |
| restitución | el `e = 0` no tiene fila en ninguna especificación: la única fuente es el comentario del código (`VesselCollision.cs:130`) y el literal de la prueba (`PropertyCollisionTests.cs:64`) | §3 D-09 |
| dos copias de inercia | `PartInertia` no tiene prueba propia | `FlightSimulator.cs:1236-1249` |

---

## 3. Contraste con la especificación

### 3.1 Lo que coincide, con su cifra

| magnitud | especificación | código | cifra |
| --- | --- | --- | --- |
| densidad por altura | `ρ = (e^{−c·h/H} − e^{−c})ρ₀`, 0 sobre `H` | `CelestialBody.cs:73-74` | equivalente |
| parámetros de la Tierra | 30 000 / 0.005 / 10 / 1.0 / 1.0 | `DefaultSolarSystem.cs:166` | equivalente |
| coeficiente de arrastre | `1.5·A·v²·ρ` | `DragModel.cs:33`, `:92` | equivalente |
| paracaídas | área equivalente 250/1.5 = 166.7 m² y descenso 5.6 m/s con 4 t (`:57`) | `DragModel.cs:64-65`, `:151` | equivalente |
| exponentes y signo del calor | 1.85 / 2.2 / 1.47 y `−500` (`:58-59`) | `ThermalModel.cs:40`, `:46`, `:52`, `:59` | equivalente |
| techo, suavizado y umbral | `(v−250)·6`, `2000+…/1.5`, 250 m/s (`:60`, `:68`) | `ThermalModel.cs:87`, `:93`, `:99`, `:81` | equivalente |
| umbral de desprendimiento | `T > tolerancia·1.03` (`:66`) | `Vessel.cs:421`, `:433` | equivalente |
| empuje e ISP del catálogo | 6 de 7 filas equivalentes, 0 divergentes | `PartCatalog.cs:202-203` (Hawk 120 tf / 240 s), `:246-247` (Titan 400/240), `:230-231`, `:216-217`, `:188-189` | ±1 % |
| tanques y masas | 11 de 30 masas secas divergentes, 1 de 5 capacidades | `PartCatalog.cs:124`, `:135`, `:150`, `:161` | R09 sin decidir (`C18QUATER-VALIDACION.md:267`) |

### 3.2 Divergencias, cada una con su cifra

**D-01 ·
La tabla dice que ORS tiene `VelocityExponent = 3.0`, `DensityExponent = 3.0` y
`HeatingScale = 20 000`, `OffsetFactor = 500.0`
positivo (`:59`) y una exponencial de `HeatingTau = 4.0` (`:62`). El código de
hoy tiene 1.85, 2.2, 1.47 (`ThermalModel.cs:40`, `:46`, `:52`), `OffsetFactor =
−500.0` (`:59`) y una absorción acumulada (`:389-419`); `HeatingTau` **no
existe** en `src/Ors.Core`. Las cifras de divergencia de esa tabla (2.1×, 2.7×, 8–10×)
describen el modelo anterior.
los dos documentos se contradicen.

**D-02 · El mismo archivo se contradice en el vacío.**
La fila 13 dice «equivalente… Corregido el 30/11/2026 (ítem 393)» y el resumen de divergencias sigue afirmando «en el
vacío … ORS solo irradia (fila 13): 3,4× más lento» (`:110-112`). El código usa
`CoolInVacuum = 10 + 1 %·T` (`ThermalModel.cs:465-483`), que es la ley del
original: la divergencia del resumen ya no existe.

**D-03 · El enfriamiento con aire sigue divergiendo 2.5×.**
La referencia sólo resta `Δt·(10+0.01·T)`; ORS suma
además la exponencial de `CoolingTau = 30` (`ThermalModel.cs:116`, `:422-424`).
La cifra publicada es 44.7 °C/s contra 18 °C/s a 800 °C (`:63`).

**D-04 · El ascenso resta velocidad efectiva con un factor que la especificación no tiene.**
La fila 8 declara `bonus = min(v_y/v·2, 0.4)`. El
código, antes del bonus, descuenta `min(v_y·2.5, v·0.5)` de la velocidad efectiva
(`ThermalModel.cs:333-336`) y después divide el bonus por **esa** velocidad
efectiva y no por `v` (`:346-348`). No hay fila de especificación para el 2.5.

**D-05 · El arrastre no genera par.**
La referencia aplica la fuerza a `Lerp(centroDeMasa, centroDeArrastre, 0.2)`; ORS la aplica en el centro de masa
(`FlightSimulator.cs:690`). Es una mecánica ausente, no una cifra.

**D-06 · El área frontal coincide en la dependencia y no en la silueta.**
Las dos son lineales en el ancho y coinciden a 1, 2, 4 y 8 m (0.5 / 1 / 2 / 4 m²,. De costado, un casco 2×8 da 4 m² en ORS
(`Vessel.cs:362-363` con coeficiente 0.5) contra los ≥ 8 m de la referencia (`:55`).

**D-07 · Las citas de línea de los documentos de contraste están corridas.**
arrastre; hoy es `:690`. `propiedades.md:69-71` cita `Editor.cs:1463` para el Δv
escrito a mano; hoy es `Editor.cs:1517`.
`Vessel.cs:264` y `:290-291`; hoy son `Vessel.cs:336` y `:362-363`.

**D-08 · El comentario de la propiedad de co-rotación describe un catálogo que no es.**
`PropertyCoRotationTests.cs:47` dice «tres cuerpos sintéticos con período
negativo» y `:64-65` dice que «el catálogo por defecto no trae ninguno»; el código
agrega **dos** (`:66-69`) y el catálogo ya trae tres retrógrados: Venus
`−20 995 200` s (`DefaultSolarSystem.cs:173`), Urano `−61 200` s (`:217`) y Plutón
`−551 800` s (`:230`). La propiedad cubre el caso; el comentario no.

**D-09 · La restitución del choque no tiene especificación.**
`matriz-riesgos.csv` fila R17 afirma «la restitución es una constante declarada».
En producción no hay constante: el impulso simplemente no tiene factor
(`VesselCollision.cs:130-139`), y el `e = 0` vive como literal de la prueba
(`PropertyCollisionTests.cs:64`). El oráculo existe y muerde —una restitución en 1
dejaba verde a la prueba vieja (`PRUEBAS-DIENTES-AGUA.md:65`) y hoy cae—, pero el
valor esperado no se apoya en ninguna fila de especificación.

**D-10 · El contacto con el terreno no tiene ley de restitución.**
Al aterrizar se anula la velocidad (`FlightSimulator.cs:851-854`): no hay rebote
ni conservación de la componente tangencial. La velocidad de impacto sí es la
relativa a la superficie (`:803`), que es la corrección del ítem 562.

**D-11 · `MassFlow` se declara en t/s y se calcula en tf/s.**
`PartDefinition.cs:166` divide empuje en tf por ISP en s. El número coincide con
t/s sólo porque el factor 9.8 de tf→kN y el `g₀` de `ISP·g₀·ṁ` se cancelan; el
consumo lo usa como t/s (`Vessel.cs:1248`). Es correcto por cancelación, no por
construcción dimensional.

**D-12 · `GravityAtRadius` no tiene la guarda de `GravityAt`.**
`CelestialBody.cs:196` divide por `r²` sin el corte de `1e-12` que sí tiene
`:205-208`. El lector del paso usa la versión con guarda
(`FlightSimulator.cs:419`); la consulta suelta queda expuesta a `r → 0`.

---

## 4. Lo que le falta a C19: campañas candidatas

C19 compara contra oráculos analíticos externos. Cada campaña nombra la fórmula
que se evalúa **fuera** del código y la tolerancia derivada, no cocinada.

| # | campaña | oráculo independiente | tolerancia (de dónde sale) | estado hoy |
| --- | --- | --- | --- | --- |
| C-01 | energía en vuelo sin fuerzas, los 40 cuerpos y `e` hasta 0.9 | `ε = v²/2 − μ/r` en la prueba | `5·T·dt·μ²/rp⁴` por paso de Euler semi-implícito (`FlightPropertyTests.cs:111-119`) | existe sólo para la Luna, `e ∈ [0.2, 0.6)` (`propiedades.md:196-205`) |
| C-02 | período medido contra `T = 2π√(a³/μ)` | cruces de periapsis en vuelo físico contra la fórmula | `ΔT/T ≤ (3/2)·(cota de energía)/|ε|`, propagada desde C-01 | no existe |
| C-03 | cónica de cada cuerpo del sistema | `v² = μ_p(2/r − 1/a)` y `T = 2π√(a³/μ_p)` sobre `CelestialBody.Orbit` | 1e-12 relativa (álgebra pura, como `PropertyGravityTests.cs:22`) | no existe |
| C-04 | momento angular en rieles, catálogo completo | `h = √(μ·p)` calculado en la prueba | 1e-12 relativa (`PropertyOrbitTests.cs:100`) | existe sólo para el dominio sintético de la Tierra |
| C-05 | residuo de Kepler en elíptica e hiperbólica del catálogo | `M = n(t−t₀)` y `M − (E − e sin E)` con `n` de la prueba | 1e-11 rad, cota 2.3e-12 (`PropertyOrbitTests.cs:60-87`) | existe sobre dominio sintético |
| C-06 | caída con aceleración constante contra `r(t) = r₀ + v₀t + ½at²` | solución exacta del movimiento uniformemente acelerado | `½·|a|·T·dt` (error acumulado del semi-implícito, un término por paso) | no existe: la identidad de un paso (`:90`) no acumula |
| C-07 | escala de empuje | `a = F/m`: 225 tf sobre 10 t debe dar 220.5 m/s² | 1e-9 relativa (`propiedades.md:74`) | no existe: la cifra se escribe a mano en `Editor.cs:1517` |
| C-08 | calor: valor y no sólo pendiente | `T = v^1.85·ρ^{1/2.2}/1.47 − 100`, luego techo y suavizado, evaluado en la prueba | 1e-12 relativa en la región pura (`T ∈ [1, 1000]`, `PropertyThermalTests.cs:59-62`) | sólo pendientes (`:85`, `:132`, `:181`) |
| C-09 | atmósfera en el borde del arrastre | `ρ(h)` de forma cerrada y `F` nula en `h = H` por continuidad | 1e-12 relativa y borde exacto (`PropertyAtmosphereTests.cs:28`) | borde medido sólo sobre la densidad |
| C-10 | anillos de gravedad | `ω = √(g/r)` y `a(d) = ω²·d`, con `a(r) = g` | 1e-12 relativa (álgebra de dos operaciones) | sólo casos cocinados |
| C-11 | trasvase inter-nave | `m₁ + m₂` constante y `min(pedido, disponible, hueco)` | 1e-12 relativa (`PropertyTransferTests.cs:79`) | la propiedad usa otra primitiva (D-§2.2-3) |
| C-12 | inercia: las dos copias | `I = m(w²+h²)/12` de una placa suelta por las dos rutas | 1e-15 relativa (una multiplicación y una división) | no existe (`Vessel.cs:613` contra `FlightSimulator.cs:1247`) |
| C-13 | acoplamiento como tabla de bordes | los tres umbrales con el valor justo por debajo y por encima | 1 % de margen, como `PropertyLimitsTests.cs:57-60` | no existe |
| C-14 | rieles y física desde el mismo estado | la energía del estado de física contra la del estado en rieles a igual `T` | la cota de C-01 | no existe |

### Bloqueos de C19 que no son de fórmula

1. **El calor necesita una decisión antes de un oráculo de valor.** La fila 12
   (exponencial de 30 s sobre el `10+1 %`) es una elección propia que la referencia
   no tiene (`ThermalModel.cs:28-31`); comparar el valor contra la referencia exige
   primero decidir si se cierra D-03.
2. **La restitución (D-09) es una decisión, no un dato.** C19 puede fijar `e = 0`
   como contrato del producto, pero no puede presentarlo como equivalencia.
3. **La silueta del arrastre (D-06) no es comparable sin polígonos por pieza.**
   Lo máximo alcanzable es la tabla de coeficientes por forma que ya anticipa
4. **
   tolerancias** (D-01, D-02, D-07): hoy publica los números del modelo anterior.

---

## 5. Riesgos de este informe

- No se ejecutó `dotnet test` ni ninguna escena: la unidad es de lectura y el
  encargo prohíbe escenas. Las cifras de tolerancia se leyeron de los archivos,
  no se observaron en una corrida.
- La cuenta de 40 cuerpos se verificó por las 39 llamadas `AddPlanet`
  (`DefaultSolarSystem.cs:164-357`) más el Sol (`:149`), no ejecutando
  `DefaultSolarSystem.Create`.
- D-03 cita la cifra publicada (44.7 °C/s contra 18) y no una medición propia; el
  cálculo sobre las constantes vigentes no se ejecutó.

## Key Learnings

- La física está implementada y cubierta en su **forma**; lo que falta casi
  siempre es el **valor**: pendientes del calor sin asíntota, área frontal sin
  silueta, restitución sin fila de especificación.
- El documento de contraste del calor quedó vencido por los ítems 392 y 393 y hoy
  contradice a
  modelo que ya no está en el árbol.
- La cobertura de C14 es amplia pero desigual: cinco mecánicas con oráculo
  independiente (gravedad, atmósfera, co-rotación, arrastre, Kepler) conviven con
  cuatro sin propiedad (anillo, acoplamiento, trasvase inter-nave, inercia
  duplicada).
