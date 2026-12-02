# C19-TOLERANCIAS — Revisión independiente de las derivaciones del 636 (ítem 648)

Revisión **analítica** de las tres tolerancias que el autor del `636` marcó como
frágiles y de los dos supuestos físicos que declaró. No se ejecutó `dotnet test`
ni Godot, no se compiló y **no se editó `C19-CAMPANAS.md`**: se audita, no se
corrige. Las cifras del árbol se leyeron del código y llevan `archivo:línea`; las
cuentas de esta revisión se resolvieron con aritmética propia sobre esos literales
y se muestran completas, para que se puedan repetir sin apelar a la palabra del
autor.

Superficie escrita: este archivo. No se tocó `analisis/pre19/`, `src/`, `game/`,
`tests/`, `tools/`, `TODO.md` ni otro informe.

**Alcance.** El documento tiene catorce campañas; acá se revisan tres. Un veredicto
`sostiene` significa que la cota se deduce de lo que el árbol ejecuta, no que la
campaña vaya a dar verde: eso necesita correrla.

---

## 0. Veredictos

| # | qué se revisó | cuenta re-derivada | veredicto | evidencia |
| --- | --- | --- | --- | --- |
| 1 | C-02 · exponente `(1−e)^{5/2}` | `(3/2)·\|dE\|/\|ε\|` con `\|dE\| = 5·T·dt·μ²/rp⁴` y `\|ε\| = μ/(2a)` da `15·T·dt·μ·a/rp⁴`; con `T = 2π·a^{3/2}/√μ` y `a = rp/(1−e)` queda `30π·dt·√μ/(rp^{3/2}(1−e)^{5/2})` | **sostiene** | C19-CAMPANAS.md:246-256; FlightPropertyTests.cs:144-156 |
| 2 | C-02 · el `20π` | el intermedio `5·T·dt·μ²/rp⁴·2a/μ` da `20π` **antes** del `3/2`; el coeficiente efectivo es `(3/2)·20π = 30π`, que reproduce los 5.209 % de la Luna y los 5.933 % de Marte que el documento publica. El `20π` suelto da 3.47 % | **sostiene tal como está escrito**; el `20π` aislado es una etiqueta engañosa y no debe usarse suelto | C19-CAMPANAS.md:253,:256,:260,:279 |
| 3 | C-02 · la regla `k` | `δ ∝ dt` en los dos términos, así que `dt' = 0.05/k` divide la cota por `k`: `k = ceil(300·δ)` da 16 (Luna, 5.209 %), 18 (Marte, 5.933 %), 7 (Hidra, 2.09 %) y **71** (Asteroide cercano, 23.4 %) | **sostiene la regla**; **debe cambiar `47` → `71`**: el mismo párrafo publica 23 %, y `300·0.23 = 69`, no 47 | C19-CAMPANAS.md:267,:271-275,:260 |
| 4 | C-02 · §0.2 paso (2), el factor `4.8·μ·r` | `4v²r²+μr = μr(9−4r/a)`; con `r/a ≥ 1−e` da `(5+4e)·μr = 8.6·μr` en `e = 0.9`. El máximo **exacto** del corchete, muestreando `ν`, es `2.865·μr` (en `ν = 224.3°`, simétrico de `135.7°`) | **sostiene la cota** (`2.4·dt²μ²/r⁴` y `5·T·dt·μ²/rp⁴` son válidas); **debe cambiar el texto del paso**, que no deriva el 4.8 de lo que escribe | C19-CAMPANAS.md:56-58,:62; FlightPropertyTests.cs:146-156 |
| 5 | C-07 · Δv a `2.5e-3` | rectángulo izquierdo confirmado. `Σ F·dt/mᵢ = 2497.9027 m/s` contra `2499.9272` de Tsiolkovsky: `−2.024 m/s` = **8.10e-4** relativo. La cota del documento (5.864 m/s = 2.34e-3) es válida y el `2.5e-3` deja 3.1× sobre el error real | **sostiene (conservador)**. El `1e-9` del inventario es imposible para una medición del simulador; sí es correcto para la identidad algebraica que ya guarda `PropertyIntegratorTests.cs:283` | FlightSimulator.cs:617,:774,:779-780; RigidBody2D.cs:93-95; PartDefinition.cs:166; Vessel.cs:299-307; C19-CAMPANAS.md:483-494 |
| 6 | C-12 · el `1e-14` | las dos copias son **la misma expresión** (`m * (w*w + h*h) / 12.0`): la diferencia es 0 bit a bit, no 1.1e-15. El modelo «cada copia puede redondear distinto» describe una reescritura, no el código. `2·5·u = 1.1e-15` y `1e-14` deja 9× | **sostiene** y es preferible a `1e-15`; **debe cambiar la justificación**. Ojo: los literales impresos de la tabla (5 decimales) no soportan ni `1e-14` (el separador difiere 2.0e-5) | Vessel.cs:613,:625; FlightSimulator.cs:1247-1248; C19-CAMPANAS.md:714-731 |
| 7 | supuesto `AltitudeAboveSeaLevel = \|r\| − Radius` | confirmado, y es la altura que usan densidad y arrastre; `Altitude` (la del terreno) existe y ninguna de las dos la usa | **confirmado**; no mueve ninguna tolerancia, fija el fixture. La cifra del §7 (`0.39`, `2.6×`) es errónea: da `0.515`, o sea `1.94×` | FlightSimulator.cs:335,:614,:355,:323-332; CelestialBody.cs:66-75; DefaultSolarSystem.cs:166; SolarSystem.cs:187 |
| 8 | supuesto «el puerto es `part.LocalCenter`» | confirmado: `Ports` proyecta `part.LocalCenter − body.LocalCenterOfMass`; con una pieza 1×1 en el origen y `LocalCenterOfMass = CenterOfMass` el puerto cae en `Position` | **confirmado**; no mueve ninguna tolerancia; es **condición del fixture** de C-13: sin ella el puerto se corre 0.707 m contra un umbral de 2.0 m | DockingRules.cs:140-151,:49-55,:87; PartInstance.cs:136-149; Vessel.cs:584,:594; FlightSimulator.cs:142 |

---

## 1. C-02 — el período contra la tercera ley

### 1.1 El integrador que el árbol usa

El documento supone Euler semiimplícito con la gravedad de la posición vieja
(`C19-CAMPANAS.md:47-52`). Es lo que hay:

- `RigidBody2D.cs:93-95` actualiza primero la velocidad y después la posición con
  la velocidad nueva.
- `FlightSimulator.cs:610` calcula la gravedad **antes** de `_rigidBody.Step`
  (`:774`), así que la aceleración es la de la posición vieja.
- `FlightSimulator.cs:533` parte el paso con `min(remaining, MaxPhysicsStep)` y
  `:82` fija `MaxPhysicsStep = 0.05`.

No hay un esquema distinto escondido: la derivación de §0.2 describe el integrador
real.

### 1.2 El exponente

Re-derivado sin mirar el documento. Con `ε = v²/2 − μ/r`, `v' = v + a·dt`,
`r' = r + v'·dt` y `a = −μ·r/r³`:

`text
Δε = dt²·μ/(2r⁵)·[ v²r² − μr − 3(r·v)² ]
`

(se verifica a mano: los términos `O(dt)` de `v'²/2` y de `−μ/r'` se cancelan
porque la gravedad es central). Es **exactamente** la fórmula de
`FlightPropertyTests.cs:144`. De ahí:

`text
|ε| = μ/(2a),  T = 2π·a^{3/2}/√μ,  a = rp/(1−e)
ΔT/T = (3/2)·|dε|/|ε|
     = (3/2)·(5·T·dt·μ²/rp⁴)·(2a/μ)
     = 15·T·dt·μ·a/rp⁴
     = 30π·dt·√μ/(rp^{3/2}·(1−e)^{5/2})
`

El exponente `5/2` **sostiene**: `(3/2)` por la tercera ley y `(1−e)` del `|ε|`
dan `5/2` al pasar `a` a `rp`. Es más fuerte que el `3/2` del período de Kepler
puro, que es lo que uno espera: la cota de energía relativa también crece con
`1/(1−e)`.

### 1.3 El `20π`

El `20π` no sale del álgebra: es lo que da el intermedio **sin** el `3/2`.

`text
5·T·dt·μ²/rp⁴ · 2a/μ = 10·T·dt·μ·a/rp⁴ = 20π·dt·√μ/(rp^{3/2}(1−e)^{5/2})
`

Con el `3/2` escrito al lado, `(3/2)·20π = 30π`, que es el coeficiente correcto y
el que reproduce los números publicados: con `dt = 0.05`, `μ = 1.42·86500² =
1.06248e10` (`DefaultSolarSystem.cs:237`) y `rp = 103800` (`1.2·R`), la Luna da
**5.209 %**, y Marte (`g = 3.61`, `R = 169500`, `DefaultSolarSystem.cs:179`) da
**5.933 %**; los dos coinciden con `:260` y `:279`. El `20π` suelto daría 3.47 %.
La fórmula sostiene como está escrita, pero el `20π` no significa nada por sí
mismo: si alguna vez se escribe la fórmula «sin el 3/2», la cota queda 1.5× corta
y la regla `k` se queda corta en la misma proporción, en silencio.

### 1.4 La regla `k`

Los dos términos de `δ` son proporcionales a `dt`: el primero por
`dt·√μ/rp^{3/2}` (el `(1−e)^{5/2}` es un factor constante) y el segundo por
`dt/T`. Por eso `δ(0.05/k) = δ(0.05)/k` es exacto y
`k = ceil(1.5·δ(0.05)/0.005) = ceil(300·δ)` es la forma correcta de llevar la cota
a 0.5 % con 1.5× de margen. La regla **sostiene**; el problema es un número:

| cuerpo | δ a `dt = 0.05` | `k = ceil(300·δ)` |
| --- | --- | --- |
| Hidra (`DefaultSolarSystem.cs:357`) | 2.09 % | 7 |
| Luna (`DefaultSolarSystem.cs:237`) | 5.209 % | 16 |
| Marte (`DefaultSolarSystem.cs:179`) | 5.933 % | 18 |
| Deimos (`DefaultSolarSystem.cs:250`) | 12.2 % | 37 |
| Asteroide cercano (`DefaultSolarSystem.cs:241`) | 23.4 % | **71** |

`C19-CAMPANAS.md:272` dice «el máximo el Asteroide cercano con 47», y el mismo
párrafo dice que su cota es del 23 %. Las dos frases no pueden ser ciertas:
`300·0.23 = 69`. Con los literales del cuerpo (`g = 0.034`, `R = 100`,
`rp_min = max(1.2R, R+1.05·max(20, 0.006R)) = 121` y `μ = 340`) la cota exacta es
23.41 %, que da **71**. La guarda `k ≤ 40` sigue excluyendo **un solo cuerpo**
—el siguiente, Deimos, queda en 37—, así que la conclusión del documento no
cambia; el número publicado sí.

### 1.5 El paso (2) de §0.2

`C19-CAMPANAS.md:56-58` escribe «el corchete se acota por `4·v²r²+μr`; con
`r/a ≤ 1+e`, para `e ≤ 0.9` el factor es `≤ 4.8·μ·r`». La cuenta no cierra:

`text
4·v²r² + μr = 4·μr(2 − r/a) + μr = μr(9 − 4·r/a)
con r/a ≥ 1−e:   ≤ μr(9 − 4(1−e)) = (5 + 4e)·μr = 8.6·μr  en e = 0.9
`

`4.8` no sale de ahí. Tampoco es el máximo exacto: muestreando la anomalía
verdadera en `e = 0.9`, el corchete vale a lo sumo `2.865·μr`. O sea que `4.8` es
una cota **válida** (queda entre 2.87 y 8.6) pero **no justificada por el texto**.
La conclusión —`dE_paso ≤ 2.4·dt²μ²/r⁴`, `|dE| ≤ 5·T·dt·μ²/rp⁴`— sostiene; lo que
debe cambiar es la derivación escrita, no la tolerancia. Conviene decir de dónde
sale el número, porque hoy es el eslabón que un lector no puede repetir.

---

## 2. C-07 — el Δv a `2.5e-3`

### 2.1 Cuál esquema corresponde al código

El rectángulo izquierdo es el correcto, y por una razón estructural, no por
inspección de una línea:

- `FlightSimulator.cs:617` aplica el empuje con `ApplyThrust`, que suma
  `direction·(empuje·G0)` al acumulador (`Vessel.cs:751`);
- `:774` integra con ese acumulador y la `Mass` del cuerpo, que es la que dejó
  `SyncRigidBodyMass` (`:1556`) **en el paso anterior**;
- `:779` recién ahí consume `MassFlow·throttle·dt` (`Vessel.cs:1248`) y `:780`
  resincroniza la masa.

Entonces `aᵢ = F/mᵢ` con `mᵢ = m₀ − i·ṁ·dt`, constante dentro del paso: eso **es**
la regla del rectángulo izquierdo sobre `∫F·dt/m(t)`, exactamente como lo describe
`C19-CAMPANAS.md:483-485`. El empuje no se recalcula con la masa del medio paso y
el consumo no se adelanta. La afirmación del documento sostiene.

### 2.2 Cuánto vale de verdad

Con el fixture (`TestVessels.cs:59-67`; Hawk 120 tf / 240 s en
`PartCatalog.cs:197-207`, tanque 18 t en `:131-138`, cápsula 4 t en `:66-81`;
`m₀ = 27.5`, `m₁ = 9.5`, `ṁ = 120/240 = 0.5`, `N = 18/0.025 = 720` pasos):

`text
Σ F·dt/mᵢ                       = 2497.9027 m/s
ISP·G0·ln(m₀/m₁) = 2352·ln(27.5/9.5) = 2499.9272 m/s
diferencia                      = −2.024 m/s   →  8.10e-4 relativo
`

El documento publica `(T·dt/2)·F·ṁ/m_min² = 5.864 m/s` = 2.34e-3. Esa expresión es
una cota **válida** (reemplaza cada `mᵢ²` por `m_min²`, que es el menor) y el
`2.5e-3` (6.25 m/s) la supera en un 7 %. Contra el error real deja **3.1×**.

Veredicto: **correcto y conservador**, no flojo. Conservador en el buen sentido:
la mitad contra la suma discreta exacta, a `1e-12`, es la que ata el código; la
mitad contra Tsiolkovsky es la que dice «esto es un cohete», y para eso un margen
de 3× sobre el error determinista del esquema es sano. Un `1e-9` ahí no sería una
prueba más fina: sería una prueba que no puede pasar nunca.

### 2.3 El `1e-9` del inventario no se contradice, mide otra cosa

`propiedades.md:74` pide «exacta en la cuenta; `1e-9` relativa al comparar contra
la simulación». Aplicado a `a = F/m` (la escala del empuje) el `1e-9` es correcto
y el documento lo reemplaza por `1e-12`, más fino. Aplicado al Δv **medido en el
simulador** es imposible: el esquema tiene 8.10e-4 de error propio, tres órdenes
arriba. Y el `1e-9` que hoy existe en el árbol (`PropertyIntegratorTests.cs:283`)
no mide el simulador: compara `Vessel.DeltaV` —un logaritmo cerrado
(`Vessel.cs:324`)— contra una integral de Simpson, las dos continuas.

Conviene que la tarjeta lo diga con esas palabras: el `1e-9` del árbol **no se
transfiere** a una medición del integrador, y por eso el `2.5e-3` no es un
aflojamiento sino un cambio de objeto medido.

---

## 3. C-12 — el `1e-14`

### 3.1 Las dos copias son la misma expresión

`text
Vessel.cs:613            double own = m * (w * w + h * h) / 12.0;
FlightSimulator.cs:1247  double inertia = part.CurrentMass * (w * w + h * h) / 12.0;
`

Mismos operandos, mismo orden de operaciones, misma constante `12.0`, mismo piso
`max(·, 1e-6)` (`Vessel.cs:625`, `FlightSimulator.cs:1248`). La diferencia es **0
bit a bit**, no `1.1e-15`. El modelo del documento —«cada copia puede redondear
distinto»— describe lo que pasaría si una de las dos se reescribiera con otro
orden o con `*(1/12)`, no lo que hace el código.

Sobre el `1e-15` que el documento descarta: **no hay ninguna prueba del árbol que
use `1e-15` como tolerancia relativa**. En `tests/` ese literal aparece sólo en un
tope absoluto de paso (`TerrainChunkTests.cs:208`) y en un comentario de
`PropertyAeroTests.cs:56` que lo usa como *error medido* de una identidad
algebraica, no como cota. El `1e-15` viene del inventario y del plan
(`PRE19-F.md:225`, `PRE19-I.md:761` y `:770`).

### 3.2 Por qué uno y no el otro

La diferencia **no** la justifica la operación: con las dos expresiones idénticas,
`1e-15` también pasaría, porque la diferencia es 0. La justifica la **robustez**: si
mañana una copia se reescribe con otro orden, la diferencia pasa a ser de pocos
`u` —del orden de `1e-15`— y una cota de `1e-15` queda en el piso del ruido,
justo donde no se distingue un redondeo de un cambio. `1e-14` cubre ese caso y
sigue estando trece órdenes por debajo del discriminador (12 → 10 da 20 %).

Veredicto: **`1e-14` sostiene y es la elección correcta**; lo que debe cambiar es
la razón escrita, que hoy atribuye a «cada copia redondea distinto» un margen que
en realidad compra robustez ante una reescritura. Decir «diferencia esperada 0,
`1e-14` por si una de las dos se reescribe» es más honesto y más útil.

### 3.3 La trampa de la tabla

La tabla congelada imprime `2.33333`, `33.33333`, `0.16667`, `0.50000`
(`C19-CAMPANAS.md:714-719`). Si la prueba compara contra **esos literales**, el
`1e-14` es imposible:

| pieza | forma cerrada | literal de la tabla | error relativo |
| --- | --- | --- | --- |
| `engine_hawk` | `3.5·8/12 = 2.333333…` | `2.33333` | 1.4e-6 |
| `tank_2x4` | `20·20/12 = 33.33333…` | `33.33333` | 1.0e-7 |
| `decoupler_2x1` | `0.4·5/12 = 0.166666…` | `0.16667` | 2.0e-5 |
| `probe_core` | `3.0·2/12 = 0.5` | `0.50000` | 0 |

El `1e-14` sólo vale si la prueba **evalúa la forma cerrada** (como hace con la
vis-viva), no si copia el número impreso. Para que la tabla sea comparable, sus
celdas tienen que ser `7/3`, `100/3`, `1/6` y `1/2`, o llevar la expresión. Es la
única cosa de C-12 que hay que cambiar, y es de la tarjeta, no de la tolerancia.

---

## 4. Los dos supuestos físicos

### 4.1 La altura del modelo es `|r| − Radius`, no la del terreno

Confirmado: `FlightSimulator.cs:335` define
`AltitudeAboveSeaLevel => _rigidBody.Position.Magnitude - CurrentBody.Radius`, y
es la que consumen la densidad (`:355`) y el paso (`:614`), que es de donde salen
arrastre y calor. La altura contra el terreno existe —`Altitude`, `:323-332`, con
`SurfaceRadiusAt`— y **no** la usa ninguna de las dos. La fórmula de densidad es
`(e^{−c·h/H} − e^{−c})·ρ₀` (`CelestialBody.cs:73-74`) con `H = 30000`,
`ρ₀ = 0.005`, `c = 10` en la Tierra (`DefaultSolarSystem.cs:166`).

Efecto sobre las tolerancias: **ninguno**. No cambia ninguna cota; fija el
fixture. Un `R + h` y un `SurfaceRadiusAt + h` no difieren en precisión, difieren
en el número que la prueba cree estar midiendo. Por eso está bien que C-08 y C-09
se monten con `R + h` (`C19-CAMPANAS.md:510-511`, `:580-582`).

Lo que sí está mal es la cifra con la que el documento justifica el cuidado
(`C19-CAMPANAS.md:1080-1085`): dice que a 20 000 m el relieve de 1890 m cambia la
densidad por `e^{−10·1890/20000} = 0.39`, o sea 2.6×. El `20000` es la altura, no
la escala: `H = 30000`. Con el `H` real y el término constante de la fórmula:

`text
ρ(20000) = 6.1362e-6   (el valor que la tarjeta usa)
ρ(21890) = 3.1620e-6   (si el fixture midiera desde el terreno)
cociente = 0.515       →  1.94×, no 2.6×
`

El aviso sigue siendo válido —un factor 1.94 en la densidad no es un redondeo—,
pero el número publicado está mal y quien lo repita va a encontrar otra cosa.

### 4.2 El puerto de acople es `part.LocalCenter`

Confirmado: `DockingRules.cs:151` proyecta
`body.LocalPointToWorld(part.LocalCenter - body.LocalCenterOfMass)`, y
`PartInstance.cs:136-149` define `LocalCenter` como el **centro** del rectángulo
de celdas de la pieza (`GridX + w/2`, `GridY + h/2`), no una cara ni un borde.

Efecto sobre las tolerancias: **ninguno**; es una condición del fixture de C-13.
Y la condición está bien elegida. Con una sola pieza 1×1 en el origen,
`LocalCenter = (0.5, 0.5)` y `CenterOfMass = weighted/mass` (`Vessel.cs:584`,
`:594`) da lo mismo, así que el puerto cae en `Position` y la distancia entre
puertos es la distancia entre cuerpos: el ángulo no contamina la medición. El
simulador publica esa asignación en `FlightSimulator.cs:142`
(`LocalCenterOfMass = vessel.CenterOfMass`), o sea que el fixture reproduce lo que
hace el vuelo. Si se omitiera, cada puerto quedaría a `|(0.5, 0.5)| = 0.707 m` del
cuerpo: el margen de 0.01 m que separan los puntos de 1.99 / 2.01 m contra el
umbral de 2.0 m quedaría muy por debajo del corrimiento, y la prueba dejaría de
medir la distancia entre naves para medir el offset del puerto. La tarjeta hace
bien en exigirlo (`C19-CAMPANAS.md:746-753`).

Ninguno de los dos supuestos toca una tolerancia. Los dos tocan el **valor
esperado** de la campaña, que es donde un error de montaje se ve como un rojo de
física.

---

## 5. Lo que no se puede verificar sin medir

1. **El rango de `k` como rango medido.** El documento no fija qué `(rp, e)`
   muestrea cada muestra (`rp ∈ [rp_min, 1.5·rp_min)`, `e ∈ [0, 0.4)`), así que
   «7 a 47» no se puede confirmar ni refutar como barrido. Lo que sí se puede
   afirmar es el máximo sobre el dominio declarado: 71, en el Asteroide cercano
   con `rp = rp_min` y `e = 0.4`. La cuenta de este informe usa los literales del
   catálogo, no una corrida.
2. **El costo por paso y la guarda de CPU.** `C19-CAMPANAS.md:270-276` acota
   `k ≤ 40` con 50 ns por paso suelto y ~1.5 s por muestra; el propio documento
   declara que es estimación (`:1070-1073`). Acá no se midió: una cifra de reloj
   no se lee del código.
3. **Los errores medidos que el `636` cita de otras pruebas.** `1.72e-2 J/kg`
   contra una cota de `2.43` (`FlightPropertyTests`, `:161-163`) y `2.3e-14`
   (`PropertyOrbitTests`) se toman como publicados, no se re-midieron.
4. **Que la campaña dé verde.** Las tres tolerancias son cotas deducidas, no
   observaciones. C-02 tiene además un término de interpolación del cruce de
   periapsis (`dt/T`, despreciable frente al 5.2 %) cuya implementación todavía
   no existe; si se interpola mal, el rojo va a venir de ahí y no de la cota.
5. **La suma de referencia de C-07.** Que la mitad a `1e-12` dé exactamente cero
   depende de que la prueba sume los 720 términos en el mismo orden que el
   integrador. Es escribible, pero hoy no está escrito.

---

## 6. Evidencia literal

`text
src/Ors.Core/Physics/RigidBody2D.cs:94-95
    Velocity += acceleration * deltaTime;  Position += Velocity * deltaTime;
src/Ors.Core/Physics/FlightSimulator.cs:610
    Vec2d gravity = GravityAt(_rigidBody.Position);
src/Ors.Core/Physics/FlightSimulator.cs:774
    _rigidBody.Step(dt, gravity);
src/Ors.Core/Physics/FlightSimulator.cs:779-780
    _vessel.ConsumeFuel(Throttle, dt);  SyncRigidBodyMass;
src/Ors.Core/Physics/FlightSimulator.cs:617
    _vessel.ApplyThrust(_rigidBody, Throttle, TurnAxis);
src/Ors.Core/Physics/FlightSimulator.cs:82 /:533
    public const double MaxPhysicsStep = 0.05;  double dt = System.Math.Min(remaining, MaxPhysicsStep);
src/Ors.Core/Parts/PartDefinition.cs:166
    public double MaxMassFlow => IsEngine && Isp > 0 ? Thrust / Isp: 0.0;
src/Ors.Core/Parts/Vessel.cs:1248
    double required = throttle > 0 ? MassFlow * throttle * deltaTime: 0.0;
src/Ors.Core/Parts/Vessel.cs:613 / src/Ors.Core/Physics/FlightSimulator.cs:1247
    double own = m * (w * w + h * h) / 12.0;... part.CurrentMass * (w * w + h * h) / 12.0;
src/Ors.Core/Parts/Vessel.cs:625 / src/Ors.Core/Physics/FlightSimulator.cs:1248
    Inertia = System.Math.Max(inertia, 1e-6);  return System.Math.Max(inertia, 1e-6);
src/Ors.Core/Physics/FlightSimulator.cs:335
    public double AltitudeAboveSeaLevel => _rigidBody.Position.Magnitude - CurrentBody.Radius;
src/Ors.Core/Physics/FlightSimulator.cs:614
    double density = CurrentBody.AtmosphericDensity(AltitudeAboveSeaLevel);
src/Ors.Core/World/CelestialBody.cs:90
    Mass = surfaceGravity * radius * radius;
src/Ors.Core/Physics/DockingRules.cs:151
    ports.Add(body.LocalPointToWorld(part.LocalCenter - body.LocalCenterOfMass));
src/Ors.Core/Parts/PartInstance.cs:148
    return new Vec2d(GridX + w / 2.0, GridY + h / 2.0);
tests/Ors.Core.Tests/PropertyIntegratorTests.cs:283
    System.Math.Abs(announced - integral) <= 1e-9 * integral
tests/Ors.Core.Tests/TerrainChunkTests.cs:208
    Assert.True(step <= directSpacing + 1e-15,
`

---

## Key Learnings

- Las tres tolerancias **sostienen como cotas**. Los tres defectos que encontré
  son de número publicado, no de fórmula: `k` máximo 47 → 71, el `4.8·μ·r` del
  paso (2) → 2.865 exacto / 8.6 genérico, y el `0.39` del §7 → 0.515. La cadena
  `O(dt²)` → `5·T·dt·μ²/rp⁴` → `30π` reproduce los 5.209 % y 5.933 % que el
  documento publica, así que el error no está en el álgebra.
- El `1e-15` de C-12 no lo decide el redondeo: las dos copias son la misma
  expresión y la diferencia es 0. `1e-14` compra robustez ante una reescritura,
  que es exactamente lo que R07 quiere vigilar; `1e-15` no compra ese margen y
  quedaría en el piso del ruido el día que una copia se reescriba. La tabla
  impresa, en cambio, no soporta ni `1e-14`: sus literales de cinco decimales
  difieren hasta 2.0e-5.
- El `1e-9` del inventario y el `2.5e-3` del `636` no se contradicen porque miden
  cosas distintas: uno es una identidad algebraica (`Vessel.DeltaV` contra
  Simpson), el otro una medición del esquema. El rectángulo izquierdo del árbol
  tiene 8.10e-4 de error propio, así que `2.5e-3` es conservador y `1e-9` sería
  imposible.
