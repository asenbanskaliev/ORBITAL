# Dientes de las suites de propiedades

Ítem 336. Las dos suites de propiedades —`OrbitalPropertyTests` (ítem 318) y
`FlightPropertyTests` (ítem 325)— no tenían ninguna mutación observada: el índice
medía **97 / 99**. Son cuatro pruebas:

| suite | prueba | invariante que afirma | veredicto |
|---|---|---|---|
| `OrbitalPropertyTests` | `EstadosAleatorios_TryCreateNoProduceOrbitaConNaN` | `TryCreate` rechaza los estados no finitos y lo que acepta no tiene NaN ni posición/velocidad infinita | **muerde** (mutaciones 1 y 2) |
| `OrbitalPropertyTests` | `OrbitaCerrada_PreservaLaEnergiaEspecificaEntreElOrigenYOtroInstante` | la propagación de la conica conserva la energía específica entre `StateAt(0)` y `StateAt(t)` | **muerde** (mutación 5 y corrección del 30/11/2026) |
| `FlightPropertyTests` | `CaidaLibreSinAtmosfera_ConservaLaEnergiaEspecificaEnDoscientosPasos` | el integrador conserva la energía específica de la caída libre | **muerde** (mutaciones 3, 4, 6 y corrección del 30/11/2026) |
| `FlightPropertyTests` | `DoscientosPasosDeVuelo_NoProducenPosicionNiVelocidadNoFinitas` | ningún paso deja posición, velocidad ni tiempo en NaN o infinito | **muerde** desde el 30/11/2026: era hueco; aserción nueva en `:324`; repetida: FALLÓ `Expected: 0,0089` / `Actual: 0` (sin gravedad) |

Ocho mutaciones en `src/`, una compilación y una corrida con `--filter` cada una.
Ninguna prueba fue modificada en esta auditoría: cada una de las cuatro cae al
menos una vez sin tocar una aserción (la de finitud del vuelo, sólo con una
inyección artificial; ver "hueco declarado"). La corrección del 30/11/2026 (ítem
376) sí agrega una aserción a la prueba de finitud; ver esa sección.

## Tabla

| # | suite | prueba | mutación (archivo:línea) | corrida | veredicto |
|---|---|---|---|---|---|
| 1 | `OrbitalPropertyTests` | `EstadosAleatorios_TryCreateNoProduceOrbitaConNaN` | `Orbital/ConicOrbit.cs:131` guarda de finitud → `if (false)` | FALLÓ en `OrbitalPropertyTests.cs:90`: `Expected: null` / `Actual: a=-972219,789e3 e=NaN pe=NaN ap=∞ T=0s`. **1 de 4** | muerde |
| 2 | `OrbitalPropertyTests` | `EstadosAleatorios_TryCreateNoProduceOrbitaConNaN` | `Orbital/ConicOrbit.cs:52` `ParabolaBand = 1e-9` → `0.0` (banda desactivada) | FALLÓ en `OrbitalPropertyTests.cs:109`: `posicion (NaN, NaN) no finita en la muestra 190 (casi parabolica) r=1,192E+006 m v=1,277E+003 m/s`. **1 de 4** | muerde |
| 3 | `FlightPropertyTests` | `CaidaLibreSinAtmosfera_ConservaLaEnergiaEspecificaEnDoscientosPasos` | `Physics/RigidBody2D.cs:93` `gravityAcceleration + _accumulatedForce / Mass` → `_accumulatedForce / Mass` (sin gravedad) | FALLÓ en `FlightPropertyTests.cs:151`: `pierde 3,714E+001 J/kg de energia en 200 pasos (tolerancia 2,5E+000)`. **1 de 4** | muerde |
| 4 | `FlightPropertyTests` | `CaidaLibreSinAtmosfera_ConservaLaEnergiaEspecificaEnDoscientosPasos` | `Physics/RigidBody2D.cs:94` `Velocity += acceleration * deltaTime` duplicado (dt aplicado dos veces a la velocidad) | FALLÓ en `FlightPropertyTests.cs:151`: `pierde 5,109E+001 J/kg de energia en 200 pasos (tolerancia 2,5E+000)`. **1 de 4** | muerde |
| 5 | `OrbitalPropertyTests` | `OrbitaCerrada_PreservaLaEnergiaEspecificaEntreElOrigenYOtroInstante` | `Orbital/ConicOrbit.cs:258` `SemiMajorAxis * SemiMajorAxis * MeanMotion` → `SemiMajorAxis * MeanMotion` (falta un factor `a` en la velocidad) | FALLÓ en `OrbitalPropertyTests.cs:162`: `pierde 8,480E+005 J/kg de energia (tolerancia 1,0E-008)`. **1 de 4** | muerde |
| 6 | `FlightPropertyTests` | `DoscientosPasosDeVuelo_NoProducenPosicionNiVelocidadNoFinitas` | `Physics/RigidBody2D.cs:93` `_accumulatedForce / Mass` → `/ (Mass - Mass)` (división por cero inyectada) | FALLÓ en `FlightPropertyTests.cs:186`: `posicion (NaN, NaN) no finita en la muestra 0 (e=0,546 rp=1,353E+005 m) paso 0`. Caen también la 3 (energía `NaN`) y la 5. **2 de 4** | muerde, pero sólo con inyección artificial |
| 7 | `FlightPropertyTests` | las dos | `Physics/RigidBody2D.cs:85` `if (deltaTime <= 0 \|\| Mass <= 0)` → `if (deltaTime <= 0)` | PASÓ: `Superado: 4, Total: 4`. **0 de 4** | equivalente |
| 8 | `FlightPropertyTests` | las dos | `Physics/FlightSimulator.cs:66` `MaxPhysicsStep = 0.05` → `0.5` | PASÓ: `Superado: 4, Total: 4`. **0 de 4** | diente corto (la prueba lee la constante) |

## Equivalencias y dientes cortos

La 7 es **equivalente**, no un hueco: la condición de masa del guarda no se puede
evaluar con verdadero en este dominio. `Mass` sale de `Vessel.TotalMass`
(`FlightSimulator.SyncRigidBodyMass`), siempre positiva, y el guarda de `dt` queda
intacto al quitar sólo la mitad de la masa; el cuerpo del `if` cubre las dos
condiciones por igual, así que retirar una que nunca se cumple no cambia nada
observable. Para que la finitud de la fila 6 se rompiera por esta vía haría falta
además una masa cero, y `Vessel.RecalculateMassProperties` no la produce con
ninguna nave.

La 8 es un **diente corto por construcción**: `FlightPropertyTests` toma el paso de
`FlightSimulator.MaxPhysicsStep` (`FlightPropertyTests.cs:58`) en lugar de un
literal, así que multiplicar el paso por diez en producción se propaga solo a la
prueba y ésta sigue midiendo una caída libre con el dt nuevo sin avisar. Medido:
con `0,5` la prueba sigue verde, o sea que el error de energía se quedó por debajo
de 2,5 J/kg incluso con diez veces el paso (con 0,05 el peor medido es 1,72e-2). Es
el mismo patrón que el oráculo dividido por `G0` del ítem 270: la prueba se ancla a
la constante que debería vigilar. Aquí no duele porque el invariante es "la energía
no se deriva", no "el paso vale 0,05"; pero conviene saberlo antes de usar esta
prueba como red de seguridad de un cambio de paso.

Ese diente corto se cerró después, en el ítem 339: la prueba ya no lee
`MaxPhysicsStep` sino que pide tramos de 0,5 s y compara la suma de error de las
dos corridas. Con el tope mutado a 0,5 s ahora cae; el rojo está en la corrección
del 30/11/2026 (ítem 376), que reprodujo la fila 8.

**Hueco declarado**: la prueba de finitud del vuelo (fila 6) no cae con ninguna
mutación de un solo punto en la cadena de vuelo. La gravedad quitada (fila 3)
produce una recta, no un NaN; el dt duplicado (fila 4) también queda finito;
ninguna fuerza del dominio (sin atmósfera, con el mando en cero y con la nave
entera) puede generar un no finito. La aserción no está muerta —la fila 6 la pone
en rojo con una división por cero—, pero hoy sólo la alcanza una inyección
artificial: la prueba protege contra una clase de regresión que el código no
produce por sí solo. Es un hueco de la prueba, no una equivalencia. Cerrado el
30/11/2026 (ítem 376) con una aserción de valor medido; ver esa corrección.

## Una mutación que no es de un punto

`Orbital/KeplerSolver.cs:42` `Sqrt(mu / (a * a * a))` → `Sqrt(mu / (a * a))`
(la constante final `MeanMotion`) cae **3 de 4**: la 2 en
`OrbitalPropertyTests.cs:162` (`pierde 7,219E+009 J/kg`) y las dos de vuelo, pero
estas últimas **no por la invariante** sino por el guarda del generador
(`FlightPropertyTests.cs:215`: `la muestra e=0,429 rp=1,683E+005 m llega a
4,213E+005 m, fuera de la esfera de Moon`). El motivo: `ConicOrbit.FromElements`
usa `MeanMotion` para armar la velocidad, de ahí sale la energía, de ahí el
semieje y de ahí la esfera de influencia de la Luna que la prueba consulta. No es
una mutación de un punto del vuelo, así que no entra en la tabla; queda anotada
para que nadie la lea como un diente del integrador.

## Corrección del 30/11/2026 — ítem 376

Las cuatro filas de la tabla de arriba entraban al índice como `sin clasificar`:
esa tabla no tenía columna de veredicto, así que el script no podía leer una y las
contaba huecos abiertos. Este apartado mide las cuatro sobre el código de hoy,
deja el veredicto en la tabla y anota, por prueba, la regla que afirma, la mutación
que la pone en rojo y la línea del rojo.

Procedimiento: una mutación por vez en `src/`, `dotnet build` del proyecto de
pruebas y una corrida con `--filter "FullyQualifiedName~PropertyTests"` sobre la
línea base `Superado: 4, Total: 4`. Cada mutación se revirtió antes de la
siguiente.

### Las cuatro pruebas

- `OrbitalPropertyTests.EstadosAleatorios_TryCreateNoProduceOrbitaConNaN` afirma que
  `TryCreate` devuelve `null` para un estado no finito (`ConicOrbit.cs:131`) y para
  una excentricidad dentro de la banda parabólica (`:52`), y que lo aceptado se
  evalúa sin NaN. Cayó al apagar la guarda de finitud (`if (false &&...)`,
  `ConicOrbit.cs:131`, rojo en `OrbitalPropertyTests.cs:90`) y al desactivar la
  banda (`1e-9` → `0.0`, rojo en `:109`, muestra 190).
- `OrbitalPropertyTests.OrbitaCerrada_PreservaLaEnergiaEspecificaEntreElOrigenYOtroInstante`
  afirma que la propagación conserva la energía entre `StateAt(0)` y `StateAt(t)`:
  `VelocityAt` arma la velocidad con `a² n D / r` y el mismo `r` que `PositionAt`,
  de modo que `v²/2 - mu/r` vale `-mu/(2a)` en cualquier instante
  (`ConicOrbit.cs:258` contra `:241`). Cayó al perder un factor `a` en la velocidad
  (`ConicOrbit.cs:258`) y al cambiar `cos` por `sin` en
  `KeplerSolver.RadiusAtTrueAnomaly` (`KeplerSolver.cs:32`); las dos en
  `OrbitalPropertyTests.cs:162`.
- `FlightPropertyTests.CaidaLibreSinAtmosfera_ConservaLaEnergiaEspecificaEnDoscientosPasos`
  afirma que `RigidBody2D.Step` aplica la gravedad y el `dt` una sola vez por paso,
  con la velocidad antes de la posición (`RigidBody2D.cs:93-95`), y que
  `AdvancePhysics` acota el paso a `MaxPhysicsStep` (`FlightSimulator.cs:66,376`).
  Cayó sin gravedad (`RigidBody2D.cs:93`), con el `dt` de la velocidad duplicado
  (`:94`) y con el tope del simulador a 0,5 s (`FlightSimulator.cs:66`); las tres
  en `FlightPropertyTests.cs:229` y `:265`.
- `FlightPropertyTests.DoscientosPasosDeVuelo_NoProducenPosicionNiVelocidadNoFinitas`
  afirma que ningún paso deja posición, velocidad ni tiempo no finitos
  (`FlightPropertyTests.cs:310-312`). Antes de esta corrección **no caía** con
  ninguna mutación del vuelo: sin gravedad y con el `dt` duplicado la prueba siguió
  con `Superado: 1, Total: 1` en las dos, porque las divisiones del camino están
  guardadas y la recta resultante sigue siendo finita. Era un hueco, no una
  equivalencia.

### El hueco de la finitud y su corrección

Se agregó una sola aserción con un valor medido: el giro del vector velocidad de la
muestra 0 a lo largo de los 200 pasos, `0,0089 rad`
(`FlightPropertyTests.cs:315-325`). No lee ninguna constante del simulador; mide lo
único que distingue un vuelo alrededor de la Luna de una recta finita.

Con la aserción puesta, la mutación que antes quedaba verde ahora cae:

`text
# RigidBody2D.cs:93  sin gravedad, con la aserción nueva
  Con error Ors.Core.Tests.FlightPropertyTests.DoscientosPasosDeVuelo_NoProducenPosicionNiVelocidadNoFinitas [26 ms]
  Mensaje de error:
   Assert.Equal Failure: Values are not within 4 decimal places
Expected: 0,0088999999999999999 (rounded from 0,0088999999999999999)
Actual:   0 (rounded from 0)
     at...\tests\Ors.Core.Tests\FlightPropertyTests.cs:line 324
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 26 ms

# RigidBody2D.cs:94  dt de la velocidad duplicado, con la aserción nueva
   Assert.Equal Failure: Values are not within 4 decimal places
Expected: 0,0088999999999999999 (rounded from 0,0088999999999999999)
Actual:   0,0178 (rounded from 0,017804710651787722)
     at...\tests\Ors.Core.Tests\FlightPropertyTests.cs:line 324
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 25 ms

# antes de la aserción, las dos mutaciones quedaban verdes
Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 46 ms
Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 49 ms
`

### Dos mutaciones que no caen, y por qué

- `KeplerSolver.Tolerance` de `1e-7` a `1e-2`: **sigue verde** (`Superado: 4,
  Total: 4`). No es un hueco: la energía de una conica armada con `r` y `v`
  consistentes vale `-mu/(2a)` sea cual sea la anomalía que devuelva el solver, así
  que la prueba mide la consistencia de las fórmulas, no la precisión de
  `EccentricAnomaly`. Una tolerancia laxa mueve la posición sobre la misma la curva,
  no la energía.
- Intercambiar las dos líneas de `RigidBody2D.Step` (posición antes de velocidad,
  o sea Euler explícito): **sigue verde** (`Superado: 4, Total: 4`). Es un diente
  corto de la tolerancia: 200 pasos de 0,05 s son 0,5 % de un periodo del dominio,
  y la deriva de energía del esquema explícito en ese tramo queda por debajo de
  los 2,43 J/kg. La prueba muerde la magnitud de la gravedad y del `dt`, no el
  esquema de integración.

### Evidencia literal

`text
línea base de la corrección: Correctas! - Con error:     0, Superado:     4, Omitido:     0, Total:     4, Duración: 84 ms

# ConicOrbit.cs:131  guarda de finitud -> if (false &&...)
  Con error Ors.Core.Tests.OrbitalPropertyTests.EstadosAleatorios_TryCreateNoProduceOrbitaConNaN [2 ms]
  Mensaje de error:
   Assert.Null Failure: Value is not null
Expected: null
Actual:   a=-972219,789e3 e=NaN pe=NaN ap=∞ T=0s
     at...\tests\Ors.Core.Tests\OrbitalPropertyTests.cs:line 90
Con error! - Con error:     1, Superado:     3, Omitido:     0, Total:     4, Duración: 75 ms

# ConicOrbit.cs:52  ParabolaBand 1e-9 -> 0.0
  Mensaje de error:
   posicion (NaN, NaN) no finita en la muestra 190 (casi parabolica) r=1,192E+006 m v=1,277E+003 m/s
     at...\tests\Ors.Core.Tests\OrbitalPropertyTests.cs:line 109
Con error! - Con error:     1, Superado:     3, Omitido:     0, Total:     4, Duración: 73 ms

# ConicOrbit.cs:258  falta un factor a en la velocidad
   muestra 0 (eliptica e_obj=0,839088 rp=1,037E+006 m) e=0,839088 a=6,442E+006 m t=6,530E+004 s pierde 8,480E+005 J/kg de energia (tolerancia 1,0E-008)
     at...\tests\Ors.Core.Tests\OrbitalPropertyTests.cs:line 162
Con error! - Con error:     1, Superado:     3, Omitido:     0, Total:     4, Duración: 75 ms

# KeplerSolver.cs:32  cos -> sin en RadiusAtTrueAnomaly
   muestra 0 (eliptica e_obj=0,839088 rp=1,037E+006 m) e=0,839088 a=6,442E+006 m t=6,530E+004 s pierde 1,313E+005 J/kg de energia (tolerancia 1,0E-008)
     at...\tests\Ors.Core.Tests\OrbitalPropertyTests.cs:line 162
Con error! - Con error:     1, Superado:     3, Omitido:     0, Total:     4, Duración: 76 ms

# RigidBody2D.cs:93  sin gravedad
   muestra 0 (e=0,429 rp=1,683E+005 m) r=1,688E+005 m v=2,997E+002 m/s pierde 3,714E+001 J/kg de energia en 200 pasos de 0,05 s (tolerancia 2,431E+000 J/kg)
     at...\tests\Ors.Core.Tests\FlightPropertyTests.cs:line 229
Con error! - Con error:     1, Superado:     3, Omitido:     0, Total:     4, Duración: 51 ms

# RigidBody2D.cs:94  dt de la velocidad duplicado
   muestra 0 (e=0,429 rp=1,683E+005 m) r=1,688E+005 m v=2,997E+002 m/s pierde 5,109E+001 J/kg de energia en 200 pasos de 0,05 s (tolerancia 2,431E+000 J/kg)
     at...\tests\Ors.Core.Tests\FlightPropertyTests.cs:line 229
Con error! - Con error:     1, Superado:     3, Omitido:     0, Total:     4, Duración: 51 ms

# FlightSimulator.cs:66  MaxPhysicsStep 0.05 -> 0.5
   el tramo de 0,5 s suma 1,250E+000 J/kg contra 1,251E-001 J/kg en 200 pasos de 0,05 s: factor 9,995 (limite 3, o sea un paso real de hasta 0,15 s)
     at...\tests\Ors.Core.Tests\FlightPropertyTests.cs:line 265
Con error! - Con error:     1, Superado:     3, Omitido:     0, Total:     4, Duración: 64 ms

# todas revertidas y recompiladas
Correctas! - Con error:     0, Superado:     4, Omitido:     0, Total:     4, Duración: 79 ms
suite completa, sin filtro:
Correctas! - Con error:     0, Superado:   751, Omitido:     0, Total:   751, Duración: 918 ms
`

### `src` y DLL de esta corrección

Agregado calculado sobre la lista ordenada de `ruta relativa + " " + hash`, unidas
por salto de línea en UTF-8, de los 91 `.cs` de `src/` (sin `obj/` ni `bin/`).

`text
src, 91 archivos fuente, SHA-256 agregado antes:   2A1A07C809C2A84A868C6C414F93099140A3ED1D57EEBF94EF344705A10EEBAD
src, 91 archivos fuente, SHA-256 agregado después: 2A1A07C809C2A84A868C6C414F93099140A3ED1D57EEBF94EF344705A10EEBAD
Ors.Core.dll SHA-256 antes:   6C4B801DC123FA98F1121A6D6AECC7DB2DCC3749E2479559792B4865F32D7351
Ors.Core.dll SHA-256 después: 6C4B801DC123FA98F1121A6D6AECC7DB2DCC3749E2479559792B4865F32D7351
Ors.Core.Tests.dll SHA-256 después: 823EAEFFABECEDEA7FFA65CACBDD3716332E08ADE08AABBC2E88A885AF8022AF
`

La DLL se recompiló después de revertir y el agregado de `src` coincide con el de
antes de la primera mutación; la de `Ors.Core` vuelve al mismo hash. La DLL de
pruebas cambia porque el archivo de la prueba de finitud cambió: es el único
cambio de la superficie de pruebas.

## Evidencia

El filtro de todas las corridas fue `--filter "FullyQualifiedName~PropertyTests"`
sobre `tests/Ors.Core.Tests/Ors.Core.Tests.csproj`, con `dotnet build` previo de
ese mismo proyecto. Ninguna corrida ejecutó otra suite.

`text
línea base, antes de mutar:
  Correctas! - Con error:     0, Superado:     4, Omitido:     0, Total:     4, Duración: 732 ms

# 1  ConicOrbit.cs:131  guarda de finitud → if (false)
  Con error Ors.Core.Tests.OrbitalPropertyTests.EstadosAleatorios_TryCreateNoProduceOrbitaConNaN [6 ms]
  Mensaje de error:
 Expected: null
 Actual:   a=-972219,789e3 e=NaN pe=NaN ap=∞ T=0s
   at <repo>-worktrees\ors-propiedades-audit\tests\Ors.Core.Tests\OrbitalPropertyTests.cs:line 90
Con error! - Con error:     1, Superado:     3, Omitido:     0, Total:     4, Duración: 186 ms

# 2  ConicOrbit.cs:52  ParabolaBand → 0.0
  Con error Ors.Core.Tests.OrbitalPropertyTests.EstadosAleatorios_TryCreateNoProduceOrbitaConNaN [6 ms]
  Mensaje de error:
   posicion (NaN, NaN) no finita en la muestra 190 (casi parabolica) r=1,192E+006 m v=1,277E+003 m/s
   at <repo>-worktrees\ors-propiedades-audit\tests\Ors.Core.Tests\OrbitalPropertyTests.cs:line 109
Con error! - Con error:     1, Superado:     3, Omitido:     0, Total:     4, Duración: 186 ms

# 3  RigidBody2D.cs:93  sin gravedad
  Con error Ors.Core.Tests.FlightPropertyTests.CaidaLibreSinAtmosfera_ConservaLaEnergiaEspecificaEnDoscientosPasos [73 ms]
  Mensaje de error:
   muestra 0 (e=0,429 rp=1,683E+005 m) r=1,688E+005 m v=2,997E+002 m/s pierde 3,714E+001 J/kg de energia en 200 pasos (tolerancia 2,5E+000)
   at <repo>-worktrees\ors-propiedades-audit\tests\Ors.Core.Tests\FlightPropertyTests.cs:line 151
Con error! - Con error:     1, Superado:     3, Omitido:     0, Total:     4, Duración: 152 ms

# 4  RigidBody2D.cs:94  dt aplicado dos veces a la velocidad
  Con error Ors.Core.Tests.FlightPropertyTests.CaidaLibreSinAtmosfera_ConservaLaEnergiaEspecificaEnDoscientosPasos [72 ms]
  Mensaje de error:
   muestra 0 (e=0,429 rp=1,683E+005 m) r=1,688E+005 m v=2,997E+002 m/s pierde 5,109E+001 J/kg de energia en 200 pasos (tolerancia 2,5E+000)
   at <repo>-worktrees\ors-propiedades-audit\tests\Ors.Core.Tests\FlightPropertyTests.cs:line 151
Con error! - Con error:     1, Superado:     3, Omitido:     0, Total:     4, Duración: 159 ms

# 5  ConicOrbit.cs:258  falta un factor a en la velocidad
  Con error Ors.Core.Tests.OrbitalPropertyTests.OrbitaCerrada_PreservaLaEnergiaEspecificaEntreElOrigenYOtroInstante [14 ms]
  Mensaje de error:
   muestra 0 (eliptica e_obj=0,839088 rp=1,037E+006 m) e=0,839088 a=6,442E+006 m t=6,530E+004 s pierde 8,480E+005 J/kg de energia (tolerancia 1,0E-008)
   at <repo>-worktrees\ors-propiedades-audit\tests\Ors.Core.Tests\OrbitalPropertyTests.cs:line 162
Con error! - Con error:     1, Superado:     3, Omitido:     0, Total:     4, Duración: 198 ms

# 6  RigidBody2D.cs:93  división por cero inyectada
  Con error Ors.Core.Tests.FlightPropertyTests.CaidaLibreSinAtmosfera_ConservaLaEnergiaEspecificaEnDoscientosPasos [80 ms]
  Mensaje de error:
   muestra 0 (e=0,429 rp=1,683E+005 m) r=1,688E+005 m v=2,997E+002 m/s pierde NaN J/kg de energia en 200 pasos (tolerancia 2,5E+000)
   at <repo>-worktrees\ors-propiedades-audit\tests\Ors.Core.Tests\FlightPropertyTests.cs:line 151
  Con error Ors.Core.Tests.FlightPropertyTests.DoscientosPasosDeVuelo_NoProducenPosicionNiVelocidadNoFinitas [1 ms]
  Mensaje de error:
   posicion (NaN, NaN) no finita en la muestra 0 (e=0,546 rp=1,353E+005 m) paso 0
   at <repo>-worktrees\ors-propiedades-audit\tests\Ors.Core.Tests\FlightPropertyTests.cs:line 186
Con error! - Con error:     2, Superado:     2, Omitido:     0, Total:     4, Duración: 96 ms

# 7  RigidBody2D.cs:85  guarda Masas → sólo deltaTime
  Correctas! - Con error:     0, Superado:     4, Omitido:     0, Total:     4, Duración: 185 ms

# 8  FlightSimulator.cs:66  MaxPhysicsStep 0.05 → 0.5
  Correctas! - Con error:     0, Superado:     4, Omitido:     0, Total:     4, Duración: 187 ms

# todas restauradas, recompiladas y con el hash de la DLL verificado
  Correctas! - Con error:     0, Superado:     4, Omitido:     0, Total:     4, Duración: 732 ms
suite completa, sin filtro:
  Correctas! - Con error:     0, Superado:   713, Omitido:     0, Total:   713, Duración: 4 ms
`

## `src/` idéntico

`text
src, 91 archivos fuente, SHA-256 agregado antes:  24DDB25A0431455B7EEA322495E157A999CE117758823B9D7F132A7C232D21E8
src, 91 archivos fuente, SHA-256 agregado después: 24DDB25A0431455B7EEA322495E157A999CE117758823B9D7F132A7C232D21E8
Ors.Core.dll SHA-256 antes:   D856FEA0767F10EDE538C41FC4BBB5F1A9D05A1976369F28A3D7E92AF79BB0FA
Ors.Core.dll SHA-256 mutada:  92046E9D2B10B2B91C8CB967CAEA3B8069AC0F63C6D736D38466016C5E0FB91F
Ors.Core.dll SHA-256 después: D856FEA0767F10EDE538C41FC4BBB5F1A9D05A1976369F28A3D7E92AF79BB0FA
Ors.Core.Tests.dll SHA-256 antes:   6EC85D845A57599E8956E21393FAF1BB213099ED33196894432AFEF74065ED6B
Ors.Core.Tests.dll SHA-256 después: 6EC85D845A57599E8956E21393FAF1BB213099ED33196894432AFEF74065ED6B
`

El hash de la DLL vuelve al valor de la línea base después de revertir y
recompilar; no se usó la fecha como prueba. El agregado de `src` es SHA-256 de la
lista ordenada de `ruta + hash` de los 91 `.cs` fuente y excluye
`src/Ors.Core/obj/` y `src/Ors.Core/bin/`, que son salida de compilación.

## Key Learnings

- Las cuatro pruebas muerden hoy: dos por la conica (finitud y banda parabólica) y
  dos por el integrador (energía y paso). La de finitud necesitó una aserción de
  valor medido —el giro del vector velocidad de la muestra 0— porque ninguna
  mutación natural del vuelo produce un no finito: las divisiones del camino están
  guardadas y una recta también es finita (corrección del 30/11/2026).
- El único punto que no muerde por la invariante es el guarda `Mass <= 0`: es
  equivalente porque el dominio no puede producir una masa no positiva, y eso hay
  que decirlo en el índice en lugar de contarlo como diente.
- La energía de una conica armada con `r` y `v` consistentes vale `-mu/(2a)` sea
  cual sea la anomalía, así que esa prueba vigila las fórmulas del propagador y no
  la precisión del solver: aflojar `KeplerSolver.Tolerance` a `1e-2` la deja verde.
  El Euler explícito sobre 0,5 % de un periodo también: el diente está en la
  magnitud de la gravedad y del `dt`, no en el esquema.

---

# Dientes de C14 y C17-b: las doce suites sin fila

Ítem 592. `cobertura-mutacion.ps1` medía **136 / 148** y nombraba doce suites sin
ninguna fila de auditoría: las diez `Property*Tests` de C14 (`Orbit`,
`Integrator`, `Gravity`, `Atmosphere`, `CoRotation`, `Aero`, `Thermal`,
`Inertia`, `Limits`, `Transfer`) y `PlayerFileTests` con `SaveSlotTests` de
C17-b. Son **38 pruebas**: 34 de propiedades y 4 de persistencia.

Cada propiedad tiene un oráculo independiente escrito en la prueba, así que la
auditoría ataca **los dos lados**: se muta la fórmula del núcleo que la prueba
vigila y se muta el oráculo de la prueba. El primer lado dice si la prueba
detecta un error de producción; el segundo dice si la aserción lee el oráculo o
pasa por casualidad. Las **diez** mutaciones que cubren ese segundo lado, una por
suite, son las que la columna `rama` marca `(oráculo)`. **Ninguna de las 38 quedó
vacía**: las 38 caen al menos una vez con una mutación del núcleo.

Método por fila: una edición; `dotnet build` del `.csproj` **absoluto** de pruebas
con `-t:Rebuild`; `dotnet test` del mismo `.csproj` con `--no-build` y `--filter`
del área; restauración **escribiendo de vuelta los bytes originales leídos antes
de mutar** y comparación de SHA-256 del archivo. Nunca hubo dos mutaciones a la
vez. **42 mutaciones distintas, 71 corridas y 71 restauraciones** (las 71 incluyen
las repeticiones con el filtro de una sola prueba para capturar su línea); las 71
restauraciones dieron el SHA-256 del archivo idéntico al de la línea base.

## Tabla

`rama` es el código mutado; `(oráculo)` marca la mutación del lado de la prueba.
`corrida` cita la línea de la aserción que falló con el archivo de prueba de hoy.
Los pipes de `\|g(r)\|/\|g(3r)\|` van escapados para no cortar la fila.

| # | suite | prueba | rama | mutación | corrida | rojo observado | veredicto |
|---|---|---|---|---|---|---|---|
| 1 | PropertyOrbitTests | PropertyOrbitTests.OrbitaPropagada_ConservaElMomentoAngularEspecifico | `Orbital/ConicOrbit.cs:258` la velocidad de la conica | `SemiMajorAxis * SemiMajorAxis * MeanMotion` → `SemiMajorAxis * MeanMotion` (falta un factor a) | FALLO en `PropertyOrbitTests.cs:231` | `muestra 0 (e=2,295393 rp=6,910E+005 m) instante 1: h=-2,789304E+003 contra 1,487913E+009 (1,000E+000 relativo, tolerancia 1,0E-012)` | muerde |
| 2 | PropertyOrbitTests | PropertyOrbitTests.OrbitaPropagada_SatisfaceLaEcuacionDeKeplerEnTodoInstante | `Orbital/ConicOrbit.cs:258` la velocidad de la conica | ídem fila 1 | FALLO en `PropertyOrbitTests.cs:168` | `la excentricidad cambio de 0,828120562876 a 1 en la muestra 0 (e=0,828121 rp=3,619E+005 m) instante 1 t=2,434E+003 s r=2,194E+006 m e=0,828121 e_prop=1 M0=9,333837E-003 M=3,141592E+000` | muerde |
| 3 | PropertyOrbitTests | PropertyOrbitTests.OrbitaPropagada_SatisfaceLaEcuacionDeKeplerEnTodoInstante | `PropertyOrbitTests.cs:140` (oráculo) el movimiento medio que la prueba deduce del estado | `Sqrt(EarthMu / (a * a * a))` → `Sqrt(EarthMu / (a * a))` | FALLO en `PropertyOrbitTests.cs:183` | `residuo de Kepler -1,628E+000 rad (tolerancia 1,0E-011) en la muestra 0 (e=0,828121 rp=3,619E+005 m) instante 1 t=2,434E+003 s r=2,194E+006 m e=0,828121 e_prop=0,828121 M0=9,333837E-003 M=7,947320E-001` | muerde |
| 4 | PropertyIntegratorTests | PropertyIntegratorTests.PasoUnico_ActualizaLaVelocidadYDespuesLaPosicionConLaVelocidadNueva | `Physics/RigidBody2D.cs:94-95` el orden del paso | posición antes de velocidad (Euler explícito) | FALLO en `PropertyIntegratorTests.cs:133` | `posicion (132446,96, -6402,627) contra (132446,958, -6402,627) en la muestra 0 r=1,326E+005 m v=2,555E+002 m/s angulo=6,2348` | muerde |
| 5 | PropertyIntegratorTests | PropertyIntegratorTests.OrbitaCircular_ElSemiImplicitoAcotaLaEnergiaYElExplicitoLaGana | `Physics/RigidBody2D.cs:94-95` el orden del paso | ídem fila 4 | FALLO en `PropertyIntegratorTests.cs:212` | `muestra 0 r=1,959E+005 m: el explicito gana 2,825E-005 relativo y el semi-implicito se desvia 2,825E-005, factor 1 (minimo 100)` | muerde |
| 6 | PropertyIntegratorTests | PropertyIntegratorTests.DeltaV_CoincideConLaIntegralDeLaAceleracionDelCohete | `Parts/Vessel.cs:270` la ecuación del cohete | `isp * MathUtil.G0 * Log(...)` → `isp * Log(...)` | FALLO en `PropertyIntegratorTests.cs:282` | `delta-v 63,028431733336 contra la integral 617,67863098669 en la muestra 0 m0=12,3531 t m1=9,5 t m_dot=5,000E-001 t/s isp=240 s quemado=5,706E+000 s` | muerde |
| 7 | PropertyIntegratorTests | PropertyIntegratorTests.PasoUnico_ActualizaLaVelocidadYDespuesLaPosicionConLaVelocidadNueva | `PropertyIntegratorTests.cs:128` (oráculo) la posición esperada del paso | `position + expectedVelocity * StepSeconds` → `position + velocity * StepSeconds` (el oráculo se vuelve explícito) | FALLO en `PropertyIntegratorTests.cs:133` | `posicion (132446,958, -6402,627) contra (132446,96, -6402,627) en la muestra 0 r=1,326E+005 m v=2,555E+002 m/s angulo=6,2348` | muerde |
| 8 | PropertyGravityTests | PropertyGravityTests.Gravedad_EnTodosLosCuerpos_SigueLaLeyDelCuadradoInverso | `World/CelestialBody.cs:210` la ley | `-Mass / sqr` → `-Mass / position.Magnitude` (r^2 → r) | FALLO en `PropertyGravityTests.cs:73` | `el cociente \|g(r)\|/\|g(3r)\| vale 3 y la ley pide 9 en la cuerpo Sun angulo 0 r=3,482048E+007 m` | muerde |
| 9 | PropertyGravityTests | PropertyGravityTests.Gravedad_EnElCentro_DevuelveCeroYLaLeyVuelveAlPasarElBorde | `World/CelestialBody.cs:210` la ley | ídem fila 8 | FALLO en `PropertyGravityTests.cs:123` | `a 1,000E-005 m la gravedad vale 9,722198E+016 y la ley pide 9,722198E+021` | muerde |
| 10 | PropertyGravityTests | PropertyGravityTests.Gravedad_EnTodosLosCuerpos_SigueLaLeyDelCuadradoInverso | `PropertyGravityTests.cs:74` (oráculo) el cociente que la ley pide | `Abs(ratio - 9.0)` → `Abs(ratio - 4.0)` | FALLO en `PropertyGravityTests.cs:73` | `el cociente \|g(r)\|/\|g(3r)\| vale 9 y la ley pide 9 en la cuerpo Sun angulo 0 r=3,482048E+007 m` | muerde |
| 11 | PropertyAtmosphereTests | PropertyAtmosphereTests.Atmosfera_JuntoAlBorde_LaDensidadConvergeACeroSinSalto | `World/CelestialBody.cs:74` la densidad | `(Exp(-Curve * ratio) - Exp(-Curve)) * SurfaceDensity` → `Exp(-Curve * ratio) * SurfaceDensity` (sin el término que anula el borde) | FALLO en `PropertyAtmosphereTests.cs:138` | `la densidad de Sun se queda en 2,725E-001 al acercarse al borde: hay un salto` | muerde |
| 12 | PropertyAtmosphereTests | PropertyAtmosphereTests.Atmosfera_EnTodosLosCuerpos_TieneBordeExactoYEsEstrictamenteDecreciente | `World/CelestialBody.cs:74` la densidad | ídem fila 11 | FALLO en `PropertyAtmosphereTests.cs:66` | `rho(0)=5,000000E-003 contra rho0(1-e^-c)=4,999989E-003 en la cuerpo Sun H=3,000000E+005 m rho0=5,000000E-003 curve=1,300000E+001` | muerde |
| 13 | PropertyAtmosphereTests | PropertyAtmosphereTests.Atmosfera_EnTodosLosCuerpos_TieneBordeExactoYEsEstrictamenteDecreciente | `PropertyAtmosphereTests.cs:64` (oráculo) la forma cerrada del extremo | `(1.0 - Exp(-air.Curve))` → `(1.0 + Exp(-air.Curve))` | FALLO en `PropertyAtmosphereTests.cs:66` | `rho(0)=4,999989E-003 contra rho0(1-e^-c)=5,000011E-003 en la cuerpo Sun H=3,000000E+005 m rho0=5,000000E-003 curve=1,300000E+001` | muerde |
| 14 | PropertyCoRotationTests | PropertyCoRotationTests.CoRotacion_EnElEcuador_LaRapidezEsDosPiRSobreElPeriodo | `Physics/CoRotation.cs:36` las dos componentes del vector | `(-ω·y, ω·x)` → `(ω·x, -ω·y)` (componentes intercambiadas) | FALLO en `PropertyCoRotationTests.cs:147` | `Assert.Equal Failure: Values differ` / `Expected: 0` / `Actual: 14428942,489755915` | muerde |
| 15 | PropertyCoRotationTests | PropertyCoRotationTests.CoRotacion_LlevaElPuntoUnaVueltaPorPeriodoEnElSentidoDelPeriodo | `Physics/CoRotation.cs:36` las dos componentes del vector | ídem fila 14 | FALLO en `PropertyCoRotationTests.cs:105` | `angulo girado 9,998013E-003 contra 1,000000E-002 (error 1,987E-006) en la muestra 0 cuerpo Earth T=4,320000E+004 s r=2,119684E+006 m` | muerde |
| 16 | PropertyCoRotationTests | PropertyCoRotationTests.CoRotacion_LlevaElPuntoUnaVueltaPorPeriodoEnElSentidoDelPeriodo | `PropertyCoRotationTests.cs:94` (oráculo) el giro esperado del paso | `expectedTurn = angularStep * stepSeconds` → `= angularStep` (sin el paso) | FALLO en `PropertyCoRotationTests.cs:105` | `angulo girado 9,999667E-003 contra 1,454441E-004 (error 9,854E-003) en la muestra 0 cuerpo Earth T=4,320000E+004 s r=2,119684E+006 m` | muerde |
| 17 | PropertyAeroTests | PropertyAeroTests.Arrastre_EsCuadraticoYOpuestoALaVelocidad | `Physics/DragModel.cs:92` la forma del arrastre | `speed * speed` → `speed` (cuadrática a lineal) | FALLO en `PropertyAeroTests.cs:91` | `el cociente F(2v)/F(v) vale 2 y la forma cuadratica pide 4 en la muestra 0 v=4,856173E+001 m/s rho=1,826685E-001 A=1,769229E+000 m^2` | muerde |
| 18 | PropertyAeroTests | PropertyAeroTests.Arrastre_LaVelocidadTerminalEquilibraElPeso | `Physics/DragModel.cs:92` la forma del arrastre | ídem fila 17 | FALLO en `PropertyAeroTests.cs:173` | `a la terminal la fuerza vale 4,959625E+002 kN y el peso 4,009749E+002 kN en la muestra 0 m=4,138968E+001 t g=9,687800E+000 m/s^2 rho=9,159501E-001 A=2,123383E+000 m^2 paracaidas=9,000000E+000 m^2 factor=1,777489E+000` | muerde |
| 19 | PropertyAeroTests | PropertyAeroTests.Arrastre_LaVelocidadTerminalEquilibraElPeso | `Physics/DragModel.cs:133` la terminal | `Sqrt(massTonnes * gravity / denominator)` → `massTonnes * gravity / denominator` | FALLO en `PropertyAeroTests.cs:163` | `la terminal anunciada es 0,6536373538 m/s y el equilibrio pide 0,8084784189 en la muestra 0 m=4,138968E+001 t g=9,687800E+000 m/s^2 rho=9,159501E-001 A=2,123383E+000 m^2 paracaidas=9,000000E+000 m^2 factor=1,777489E+000` | muerde |
| 20 | PropertyAeroTests | PropertyAeroTests.Arrastre_EsCuadraticoYOpuestoALaVelocidad | `PropertyAeroTests.cs:92` (oráculo) el cociente que la forma cuadrática pide | `Abs(ratio - 4.0)` → `Abs(ratio - 2.0)` | FALLO en `PropertyAeroTests.cs:91` | `el cociente F(2v)/F(v) vale 4 y la forma cuadratica pide 4 en la muestra 0 v=4,856173E+001 m/s rho=1,826685E-001 A=1,769229E+000 m^2` | muerde |
| 21 | PropertyAeroTests | PropertyAeroTests.Arrastre_SeMideEnElMarcoDelAireYNoEnElInercial | `Physics/CoRotation.cs:46` la velocidad relativa al aire | `velocity - VelocityAt(body, position)` → `velocity` | FALLO en `PropertyAeroTests.cs:219` | `Assert.Equal Failure: Values differ` / `Expected: 0` / `Actual: 66,855429633809123` | muerde |
| 22 | PropertyThermalTests | PropertyThermalTests.CalorDeEquilibrio_TienePendienteUnoComaOchentaYCincoEnLaVelocidad | `Physics/ThermalModel.cs:40` el exponente de la velocidad | `VelocityExponent = 1.85` → `1.9` | FALLO en `PropertyThermalTests.cs:113` | `con densidad 1,000E-013 la pendiente en la velocidad es 1,9 y la especificacion fija 1,85 (13 puntos)` | muerde |
| 23 | PropertyThermalTests | PropertyThermalTests.CalorDeEquilibrio_TienePendienteUnMedioComaDosEnLaDensidad | `Physics/ThermalModel.cs:343` el índice de la raíz de la densidad | `Pow(density, 1.0 / DensityExponent)` → `Pow(density, 1.0 / 2.0)` | FALLO en `PropertyThermalTests.cs:161` | `a 1,200E+003 m/s la pendiente en la densidad es 0,5 y la especificacion fija 1/2,2 = 0,454545454545 (8 puntos)` | muerde |
| 24 | PropertyThermalTests | PropertyThermalTests.CalorDeEquilibrio_TienePendienteUnoComaOchentaYCincoEnLaVelocidad | `PropertyThermalTests.cs:38` (oráculo) el exponente de la especificación | `VelocityExponent = 1.85` → `1.9` | FALLO en `PropertyThermalTests.cs:113` | `con densidad 1,000E-013 la pendiente en la velocidad es 1,85 y la especificacion fija 1,9 (10 puntos)` | muerde |
| 25 | PropertyThermalTests | PropertyThermalTests.CalorDeEquilibrio_ArrancaEnLosDoscientosCincuentaMetrosPorSegundo | `Physics/ThermalModel.cs:81` el umbral de calentamiento | `MinHeatVelocity = 250.0` → `240.0` | FALLO en `PropertyThermalTests.cs:195` | `Assert.Equal Failure: Values differ` / `Expected: 0` / `Actual: 33,628709342481841` | muerde |
| 26 | PropertyInertiaTests | PropertyInertiaTests.InerciaDeUnaPieza_CoincideConLaFormulaEnLaNaveYEnElEscombro | `Parts/Vessel.cs:551` el momento propio de la placa | `m * (w * w + h * h) / 12.0` → `/ 6.0` | FALLO en `PropertyInertiaTests.cs:160` | `muestra 0: la nave de una pieza tank_2x4 con rotacion 2 tiene inercia 6,666667E+001 y la formula da 3,333333E+001` | muerde |
| 27 | PropertyInertiaTests | PropertyInertiaTests.Inercia_CoincideConLaIntegralNumericaDeR2Dm | `Parts/Vessel.cs:551` el momento propio de la placa | ídem fila 26 | FALLO en `PropertyInertiaTests.cs:124` | `muestra 0: inercia 7,985213E-001 contra la integral 6,026744E-001 (3,250E-001 relativo, tolerancia 1,389E-004) con 2 piezas` | muerde |
| 28 | PropertyInertiaTests | PropertyInertiaTests.Inercia_EsPositivaYAumentaAlAlejarUnaPiezaDelCentroDeMasa | `Parts/Vessel.cs:553` el teorema de ejes paralelos | `inertia += own + m * distanceSqr` → `inertia += own` | FALLO en `PropertyInertiaTests.cs:221` | `separar la pieza de 4 a 7 no aumento la inercia: 6,666667E+001 contra 6,666667E+001` | muerde |
| 29 | PropertyInertiaTests | PropertyInertiaTests.Inercia_CoincideConLaIntegralNumericaDeR2Dm | `Parts/Vessel.cs:553` el teorema de ejes paralelos | ídem fila 28 | FALLO en `PropertyInertiaTests.cs:124` | `muestra 0: inercia 1,958333E-001 contra la integral 6,026744E-001 (6,751E-001 relativo, tolerancia 1,389E-004) con 2 piezas` | muerde |
| 30 | PropertyInertiaTests | PropertyInertiaTests.InerciaDeUnaPieza_CoincideConLaFormulaEnLaNaveYEnElEscombro | `Physics/FlightSimulator.cs:1228` la copia del escombro | `part.CurrentMass * (w * w + h * h) / 12.0` → `/ 6.0` | FALLO en `PropertyInertiaTests.cs:193` | `el escombro engine_hawk con rotacion 0 tiene inercia 4,666667E+000 y la formula da 2,333333E+000` | muerde |
| 31 | PropertyInertiaTests | PropertyInertiaTests.InerciaDeUnaPieza_CoincideConLaFormulaEnLaNaveYEnElEscombro | `PropertyInertiaTests.cs:250` (oráculo) la fórmula de la placa | `mass * (width * width + height * height) / 12.0` → `/ 6.0` | FALLO en `PropertyInertiaTests.cs:160` | `muestra 0: la nave de una pieza tank_2x4 con rotacion 2 tiene inercia 3,333333E+001 y la formula da 6,666667E+001` | muerde |
| 32 | PropertyLimitsTests | PropertyLimitsTests.BandaParabolica_RechazaDentroYAceptaFueraDelBorde | `Orbital/ConicOrbit.cs:52` la banda de la parábola | `ParabolaBand = 1e-9` → `0.0` | FALLO en `PropertyLimitsTests.cs:79` | `Assert.Null Failure: Value is not null` / `Expected: null` / `Actual: a=6974298833354370e3 e=1 pe=804020,453e3 ap=13948597665904700e3 T=3711491481179600000s` | muerde |
| 33 | PropertyLimitsTests | PropertyLimitsTests.Paracaidas_CambiaDeFaseJustoEnElVeintePorCientoDeLaAltura | `Physics/ParachuteRules.cs:98` la fracción de apertura total | `FullOpenHeightFraction = 0.2` → `0.5` | FALLO en `PropertyLimitsTests.cs:148` | `Assert.Equal Failure: Values differ` / `Expected: Partial` / `Actual: Full` | muerde |
| 34 | PropertyLimitsTests | PropertyLimitsTests.CalorYArrastre_RechazanPorDebajoDelUmbralYAceptanPorEncima | `Physics/DragModel.cs:86` el piso de rapidez del arrastre | `if (speed < 0.01` → `if (speed < 0.0` | FALLO en `PropertyLimitsTests.cs:119` | `Assert.Equal Failure: Values differ` / `Expected: 0` / `Actual: 0,00046225391688812216` | muerde |
| 35 | PropertyLimitsTests | PropertyLimitsTests.Paracaidas_CambiaDeFaseJustoEnElVeintePorCientoDeLaAltura | `PropertyLimitsTests.cs:44` (oráculo) la fracción de la especificación | `FullOpenFraction = 0.2` → `0.5` | FALLO en `PropertyLimitsTests.cs:149` | `Assert.Equal Failure: Values differ` / `Expected: Full` / `Actual: Partial` | muerde |
| 36 | PropertyTransferTests | PropertyTransferTests.Trasvase_ConservaLaMasaTotalYNoSuperaLaCapacidadDelDestino | `Parts/Vessel.cs:1304` lo que se mueve | `Min(amount, Min(available, freeSpace))` → `Min(amount, available)` (sin el espacio libre del destino) | FALLO en `PropertyTransferTests.cs:82` | `el destino quedo en 2,172918E+001 sobre una capacidad de 1,800000E+001 en la muestra 1 origen=2,520139E+000 destino=2,172918E+001 pedido=4,508459E+000 capacidad=1,800000E+001` | muerde |
| 37 | PropertyTransferTests | PropertyTransferTests.Trasvase_ConservaLaMasaTotalYNoSuperaLaCapacidadDelDestino | `Parts/Vessel.cs:1306` el débito del origen | `source.SetAmount(resource, available - moved)` → `available` | FALLO en `PropertyTransferTests.cs:78` | `la masa total paso de 2,424932E+001 a 2,502860E+001 en la muestra 1 origen=7,028598E+000 destino=1,800000E+001 pedido=4,508459E+000 capacidad=1,800000E+001` | muerde |
| 38 | PropertyTransferTests | PropertyTransferTests.TrasvaseRechazado_NoMutaElEstadoYDevuelveElMotivo | `Parts/Vessel.cs:1300` el motivo del destino lleno | `"El destino ya está lleno."` → `"El destino no tiene espacio."` | FALLO en `PropertyTransferTests.cs:168` | `Assert.Equal Failure: Strings differ` / `Expected: "El destino ya está lleno."` / `Actual: "El destino no tiene espacio."` | muerde |
| 39 | PropertyTransferTests | PropertyTransferTests.TrasvaseRechazado_NoMutaElEstadoYDevuelveElMotivo | `Parts/Vessel.cs:1256` la guarda de la cantidad | `if (!(amount > 0))` → `if (amount < 0)` (el cero deja de rechazarse) | FALLO en `PropertyTransferTests.cs:168` | `Assert.Equal Failure: Strings differ` / `Expected: "La cantidad a transferir tiene que ser po"···` / `Actual: "El destino ya está lleno."` | muerde |
| 40 | PropertyTransferTests | PropertyTransferTests.TrasvaseRechazado_NoMutaElEstadoYDevuelveElMotivo | `PropertyTransferTests.cs:149` (oráculo) el motivo esperado | `"El destino ya está lleno."` → `"El destino no tiene espacio."` | FALLO en `PropertyTransferTests.cs:168` | `Assert.Equal Failure: Strings differ` / `Expected: "El destino no tiene espacio."` / `Actual: "El destino ya está lleno."` | muerde |
| 41 | PlayerFileTests | PlayerFileTests.Escritura_DejaLaVersionAnteriorEnElRespaldo | `Persistence/PlayerFile.cs:112` el destino del respaldo | `File.Replace(temp, target, target + BackupSuffix,...)` → `target + TempSuffix` | FALLO en `PlayerFileTests.cs:65` | `System.IO.IOException: No se puede quitar el archivo para ser reemplazado.` / `at Ors.Core.Persistence.PlayerFile.Swap(...) line 112` | muerde |
| 42 | PlayerFileTests | PlayerFileTests.Escritura_NoDejaTemporalesEnElDirectorio | `Persistence/PlayerFile.cs:112` el destino del respaldo | ídem fila 41 | FALLO en `PlayerFileTests.cs:97` | `System.IO.IOException: No se puede quitar el archivo para ser reemplazado.` / `at Ors.Core.Persistence.PlayerFile.Write(...) line 67` | muerde |
| 43 | PlayerFileTests | PlayerFileTests.Carrera_QueLaCompilacionNoEntiende_DejaRecuperableElArchivoAnterior | `Persistence/PlayerFile.cs:112` el destino del respaldo | ídem fila 41 | FALLO en `PlayerFileTests.cs:286` | `System.IO.IOException: No se puede quitar el archivo para ser reemplazado.` | muerde |
| 44 | PlayerFileTests | PlayerFileTests.TodosLosEscritoresDelNucleo_DejanRespaldoDeLaVersionAnterior | `Persistence/PlayerFile.cs:112` el destino del respaldo | ídem fila 41 | FALLO en `PlayerFileTests.cs:247` | `System.IO.IOException: No se puede quitar el archivo para ser reemplazado.` / `at Ors.Core.Persistence.SaveGameService.Save(...) SaveGame.cs:line 1010` | muerde |
| 45 | PlayerFileTests | PlayerFileTests.Escritura_DejaLaVersionAnteriorEnElRespaldo | `Persistence/PlayerFile.cs:66-67` la escritura y el intercambio | `WriteThrough(temp, content); Swap(temp, target);` → `WriteThrough(target, content);` (sin temporal ni respaldo) | FALLO en `PlayerFileTests.cs:68` | `la escritura no dejo respaldo de la version anterior` | muerde |
| 46 | PlayerFileTests | PlayerFileTests.Escritura_NoDejaTemporalesEnElDirectorio | `Persistence/PlayerFile.cs:66-67` la escritura y el intercambio | ídem fila 45 | FALLO en `PlayerFileTests.cs:105` | `Assert.Equal Failure: Collections differ` / `Expected: ["partida.json", "partida.json.bak"]` / `Actual: ["partida.json"]` | muerde |
| 47 | PlayerFileTests | PlayerFileTests.Escritura_QueNoPuedeEscribirElTemporal_NoTocaElArchivoVivo | `Persistence/PlayerFile.cs:66-67` la escritura y el intercambio | ídem fila 45 | FALLO en `PlayerFileTests.cs:124` | `Assert.NotNull Failure: Value is null` | muerde |
| 48 | PlayerFileTests | PlayerFileTests.Escritura_QueNoPuedeReemplazar_NoTocaElArchivoVivo | `Persistence/PlayerFile.cs:66-67` la escritura y el intercambio | ídem fila 45 | FALLO en `PlayerFileTests.cs:145` | `Assert.NotNull Failure: Value is null` | muerde |
| 49 | PlayerFileTests | PlayerFileTests.Carrera_QueLaCompilacionNoEntiende_DejaRecuperableElArchivoAnterior | `Persistence/PlayerFile.cs:66-67` la escritura y el intercambio | ídem fila 45 | FALLO en `PlayerFileTests.cs:298` | `el saldo y los desbloqueos de la carrera anterior se perdieron sin respaldo` | muerde |
| 50 | PlayerFileTests | PlayerFileTests.TodosLosEscritoresDelNucleo_DejanRespaldoDeLaVersionAnterior | `Persistence/PlayerFile.cs:66-67` la escritura y el intercambio | ídem fila 45 | FALLO en `PlayerFileTests.cs:249` | `partida.json: el segundo guardado no dejo respaldo del primero` | muerde |
| 51 | PlayerFileTests | PlayerFileTests.Carrera_ConEscrituraFallida_ConservaElArchivoAnterior | `Persistence/PlayerFile.cs:66-67` la escritura y el intercambio | ídem fila 45 | FALLO en `PlayerFileTests.cs:319` | `Assert.NotNull Failure: Value is null` | muerde |
| 52 | PlayerFileTests | PlayerFileTests.Escritura_DejaLaVersionAnteriorEnElRespaldo | `Persistence/PlayerFile.cs:112` el orden del intercambio | `File.Replace(temp, target, target + BackupSuffix,...)` → `File.Delete(target); File.Move(temp, target);` (la ruta viva primero, sin respaldo) | FALLO en `PlayerFileTests.cs:68` | `la escritura no dejo respaldo de la version anterior` | muerde |
| 53 | PlayerFileTests | PlayerFileTests.Escritura_NoDejaTemporalesEnElDirectorio | `Persistence/PlayerFile.cs:112` el orden del intercambio | ídem fila 52 | FALLO en `PlayerFileTests.cs:105` | `Assert.Equal Failure: Collections differ` / `Expected: ["partida.json", "partida.json.bak"]` / `Actual: ["partida.json"]` | muerde |
| 54 | PlayerFileTests | PlayerFileTests.Escritura_QueNoPuedeReemplazar_NoTocaElArchivoVivo | `Persistence/PlayerFile.cs:112` el orden del intercambio | ídem fila 52 | FALLO en `PlayerFileTests.cs:145` | `Assert.NotNull Failure: Value is null` | muerde |
| 55 | PlayerFileTests | PlayerFileTests.Carrera_QueLaCompilacionNoEntiende_DejaRecuperableElArchivoAnterior | `Persistence/PlayerFile.cs:112` el orden del intercambio | ídem fila 52 | FALLO en `PlayerFileTests.cs:298` | `el saldo y los desbloqueos de la carrera anterior se perdieron sin respaldo` | muerde |
| 56 | PlayerFileTests | PlayerFileTests.TodosLosEscritoresDelNucleo_DejanRespaldoDeLaVersionAnterior | `Persistence/PlayerFile.cs:112` el orden del intercambio | ídem fila 52 | FALLO en `PlayerFileTests.cs:249` | `partida.json: el segundo guardado no dejo respaldo del primero` | muerde |
| 57 | PlayerFileTests | PlayerFileTests.Escritura_ProduceLosMismosBytesQueElEscritorAnterior | `Persistence/PlayerFile.cs:90` la codificación del temporal | `new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)` → `true` (marca de orden) | FALLO en `PlayerFileTests.cs:169` | `Assert.Equal Failure: Collections differ` / `Expected: [123, 10, 32, 32, 34, ···]` / `Actual: [239, 187, 191, 123, 10, ···]` | muerde |
| 58 | PlayerFileTests | PlayerFileTests.Escritura_QueNoPuedeReemplazar_NoTocaElArchivoVivo | `Persistence/PlayerFile.cs:71` el descarte del temporal | `catch { Discard(temp); throw; }` → `catch { throw; }` | FALLO en `PlayerFileTests.cs:147` | `un intercambio fallido dejo el temporal en el directorio` | muerde |
| 59 | PlayerFileTests | PlayerFileTests.Escritura_SinArchivoPrevio_NoDejaRespaldo | `Persistence/PlayerFile.cs:104-108` la rama sin archivo previo | `File.Move(temp, target)` → `File.Copy(temp, target + BackupSuffix); File.Move(temp, target);` (respaldo sin versión anterior) | FALLO en `PlayerFileTests.cs:85` | `no hay version anterior que respaldar` | muerde |
| 60 | SaveSlotTests | SaveSlotTests.Guardado_ConUnaNave_EscribeUnaPartidaIndividual | `Persistence/SaveSlotService.cs:27` la frontera de la flota | `Vessels.Count > 1` → `> 0` | FALLO en `SaveSlotTests.cs:116` | `una flota de una nave se guarda como partida individual` | muerde |
| 61 | SaveSlotTests | SaveSlotTests.LaDecisionDeFormato_SeEscribeUnaSolaVezPorNave | `Persistence/SaveSlotService.cs:27` la frontera de la flota | ídem fila 60 | FALLO en `SaveSlotTests.cs:154` | `Assert.False Failure` / `Expected: False` / `Actual: True` | muerde |
| 62 | SaveSlotTests | SaveSlotTests.Guardado_ConDosNaves_EscribeElSobreDeFlota | `Persistence/SaveSlotService.cs:27` la frontera de la flota | `Vessels.Count > 1` → `> 2` | FALLO en `SaveSlotTests.cs:91` | `con dos naves el archivo tiene que ser el sobre de flota` | muerde |
| 63 | SaveSlotTests | SaveSlotTests.LaDecisionDeFormato_SeEscribeUnaSolaVezPorNave | `Persistence/SaveSlotService.cs:27` la frontera de la flota | ídem fila 62 | FALLO en `SaveSlotTests.cs:156` | `Assert.True Failure` / `Expected: True` / `Actual: False` | muerde |
| 64 | SaveSlotTests | SaveSlotTests.Guardado_SinFlota_EscribeUnaPartidaIndividual | `Persistence/SaveSlotService.cs:27` la guarda de la flota nula | `fleet is not null && Vessels.Count > 1` → `fleet is null \|\| Vessels.Count > 1` | FALLO en `SaveSlotTests.cs:139` | `System.ArgumentNullException: Value cannot be null. (Parameter 'fleet')` / `at Ors.Core.Persistence.FleetSaveService.Save(...) FleetSave.cs:line 243` | muerde |
| 65 | SaveSlotTests | SaveSlotTests.LaDecisionDeFormato_SeEscribeUnaSolaVezPorNave | `Persistence/SaveSlotService.cs:27` la guarda de la flota nula | ídem fila 64 | FALLO en `SaveSlotTests.cs:153` | `Assert.False Failure` / `Expected: False` / `Actual: True` | muerde |

## Las dos pruebas que se cubren de rebote

`PlayerFileTests.Escritura_QueNoPuedeEscribirElTemporal_NoTocaElArchivoVivo` y
`SaveSlotTests.Guardado_SinFlota_EscribeUnaPartidaIndividual` no tenían una
mutación propia de su rama: la primera cae porque la escritura directa ya no
falla cuando el temporal está ocupado (fila 47) y la segunda porque quitar la
guarda de la flota nula manda `null` a `FleetSaveService` (fila 64). Las dos son
la misma clase de error que la fila que las tumba, así que no se agregó ninguna
mutación artificial.

## La mutación que no cayó, y por qué es equivalente

| # | rama | mutación | qué se observó | por qué no cuenta como diente |
|---|---|---|---|---|
| S1 | `World/CelestialBody.cs:74` la forma de la caída | `Exp(-Curve * ratio)` → `Exp(-Curve * ratio * ratio)` | **VERDE**: `Correctas! - Con error: 0, Superado: 2, Omitido: 0, Total: 2, Duración: 107 ms` | **equivalente respecto del oráculo declarado**: `PropertyAtmosphereTests` afirma el borde exacto, el valor en la superficie y la monotonía, no la forma punto por punto (`:11-19`). Con `ratio²` el valor en 0 no cambia, la caída sigue siendo estrictamente monótona y en el borde sigue anulándose, así que las tres invariantes se cumplen. La forma exponencial de la curva no la vigila esta suite |

## Recuento al cerrar

| veredicto | mutaciones | filas |
|---|---:|---:|
| detectadas (al menos un rojo observado) | 41 | 65 |
| supervivientes | 1 (S1) | 0 |
| equivalentes (justificadas por el dominio) | 1 (S1, la misma) | 0 |
| inválidas (no compilan o rompen el arnés) | 0 | 0 |
| **total** | **42** | **65** |

De las 65 filas, **10 son del oráculo**, una por suite de propiedades: las diez
caen, así que ninguna aserción está pasando por casualidad. Las **38 pruebas** de
las doce suites quedan con al menos una fila, y el índice pasa de **136 / 148** a
**148 / 148** con **0** suites sin auditar.

## `src/` idéntico

`text
src, 109 archivos.cs, SHA-256 agregado antes de la primera mutación: 6D6C56CE913E3E5C1A2A29AD0FD8D0C690A0B9B2BB4F7F614FDF06318040930D
src, 109 archivos.cs, SHA-256 agregado al cerrar:                    6D6C56CE913E3E5C1A2A29AD0FD8D0C690A0B9B2BB4F7F614FDF06318040930D
`

El agregado es el SHA-256 de la concatenación, en orden de ruta, de los SHA-256
en hexadecimal de cada `.cs` de `src/` (sin `bin/` ni `obj/`), unidos por salto de
línea. `tests/` volvió al byte de la línea base: las doce mutaciones del oráculo
se restauraron leyendo y escribiendo de vuelta los bytes originales, y el SHA-256
de cada archivo de prueba es el de antes de la primera mutación.

## Cierre

`text
dotnet test <repo>-worktrees\ors-dientes-propiedades\tests\Ors.Core.Tests\Ors.Core.Tests.csproj   (al cerrar)
  Correctas! - Con error:     0, Superado:  1145, Omitido:     0, Total:  1145, Duración: 1 s - Ors.Core.Tests.dll (net8.0)
`

`text
pwsh tools/cobertura-mutacion.ps1   (al cerrar)
== Informes leidos: 64
   tablas de auditoria: 69
   tablas ignoradas (no son de auditoria): 54
   suites con auditoria: 148 / 148
   suites sin auditoria: 0
   pruebas auditadas: 449 de 1145 (39,2 %)
   veredictos (filas): muerde 726 | diente corto 8 | no muerde 23 | sin clasificar 10
   filas de hueco: 41  ->  abiertas 0 | cerradas despues 41
   abiertas por veredicto: diente corto 0 | no muerde 0 | sin clasificar 0
== Huecos abiertos (0)
   449 auditadas + 696 en suites auditadas sin auditar + 0 en suites sin auditar = 1145   [OK]
== Suites sin auditoria (0), orden alfabetico
== Filas no resueltas: 13
`

La suma de control cierra: **449 auditadas + 696 en suites auditadas sin auditar +
0 en suites sin auditar = 1145**, que es la fila de `--list-tests`. Las **13 filas
no resueltas** son las mismas de antes; las dos de este informe
(`PRUEBAS-DIENTES-PROPIEDADES.md:30` y `:31`, `FlightPropertyTests.las dos`) son
de la tabla del ítem 336 y no del 592. Las dos tablas nuevas que no son de
auditoría (equivalencia y recuento) dejan `tablas ignoradas` en 54: dos más que
las 52 de antes.

Las **6 pruebas citadas sólo en prosa** son las mismas seis de antes: la lista no
cambia porque ninguna fila de este informe cae en ese caso.

## Lo que se hizo y lo que no

- **Se tocó `tests/` sólo para mutar y revertir.** Ninguna aserción nueva: las 38
  pruebas ya morían con una mutación del núcleo, así que el ítem no necesitó
  agregar un diente. La única escritura permanente de esta unidad es este
  informe.
- **No se lanzó Godot** y no se tocó `game/`, `tools/`, `TODO.md` ni `PRUEBAS.md`:
  otra unidad.
- **El barrido se hizo con un guion de usar y tirar** en
  `%LOCALAPPDATA%\Temp\opencode\ors-mut-592*.ps1`, fuera del
  worktree. No quedó en el árbol: `git status --short` cierra vacío.

## Key Learnings

- Una propiedad con oráculo independiente se audita por los dos lados: mutar el
  núcleo dice si detecta el error de producción y mutar el oráculo dice si la
  aserción lo lee. Diez mutaciones del oráculo, diez rojos: ninguna de estas
  propiedades estaba verde por casualidad.
- La propiedad de la atmósfera fija el borde, el valor en la superficie y la
  monotonía, no la forma de la caída: cambiar `h` por `h²` en el exponente la
  deja verde y el cambio es equivalente respecto de lo que la prueba declara. Se
  dice en la tabla de equivalencias, no se cuenta como diente.
- Un solo punto de `PlayerFile` muerde nueve pruebas: escribir directo en la ruta
  viva (sin temporal ni respaldo) pone en rojo siete de las nueve, y la
  codificación con marca de orden se lleva la que compara bytes.
