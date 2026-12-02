# Pruebas con dientes: acople, superficies de control y guardado

Verificación por mutación de tres grupos que quedaban sin auditar: el acople de
naves (`DockingRules` / `VesselMerge`), la superficie de control
(`ControlSurfaceRules`) y el guardado (`SaveGameService`).

Una prueba **muerde** si falla al neutralizar la regla que declara verificar. Si
sigue verde con la regla desactivada, existe, compila y da falsa confianza: es
el caso que ya pasó con la guarda de `HasControl` del aborto.

Las tres rondas anteriores cubrieron aborto, booster, tracción, térmica, física,
bases y zona; el agua se audita aparte. Esta tanda no repite pruebas ya
auditadas: `BaseSaveTests.UnaNaveAnclada_SeGuardaAncladaYSeCargaAnclada` ya
figura como caso 3 de `PRUEBAS-DIENTES-BASES.md`, así que acá se elige la otra
prueba de guardado que fija un campo con un valor concreto.

## Método

Por cada prueba:

1. Se leyó la prueba y la regla que declara verificar en su fuente.
2. Se neutralizó la regla con el cambio mínimo, sin tocar las aserciones.
3. Se corrió **sólo esa prueba**, con
   `dotnet test --filter "FullyQualifiedName~<Método>"`, una corrida por caso.
   La suite completa no se ejecutó; sí se compiló.
4. Se restauró el código y se repitió la corrida para confirmar que vuelve a
   verde.
5. Al terminar se comparó el SHA-256 de cada archivo `.cs` de `src/` contra el
   de partida: la huella agregada quedó idéntica.

Las seis pruebas estaban verdes antes de empezar y volvieron a verde al terminar
(6 superadas, 0 con error en la corrida final con los seis filtros).

## Resumen

**Cinco de seis muerden de forma completa.** La cuarta
(`ControlSurfaceTests.SinDensidad_LaAletaNoGeneraPar`) muerde la regla de la
fórmula —una aleta que ignore el aire la hace fallar— pero **no** la conexión
atmósfera→aleta: con la densidad atmosférica forzada a cero la prueba sigue
verde. Es la única con un flanco descubierto y la única que necesita una
aserción nueva.

| # | Prueba | Regla mutada | Mutación aplicada (archivo:línea) | Corrida | Veredicto |
|---|--------|--------------|-----------------------------------|---------|-----------|
| 1 | `DockingTests.FusionarNaves_SumaLaMasa` | Fusionar dos naves deja en el anfitrión la masa de ambas | `added.Attached = false;` tras `host.AddPart(...)` en `src/Ors.Core/Physics/VesselMerge.cs:70` (las piezas del invitado entran desprendidas y no suman masa) | `FALLÓ` (`Assert.Equal(expected, host.TotalMass, 6)`, `DockingTests.cs:171`) | **Muerde** |
| 2 | `DockingTests.AlFusionar_LaIntegridadDelInvitadoSobrevive` | La pieza copiada al acoplar conserva la integridad del invitado | `target.Integrity = 1.0;` en `src/Ors.Core/Physics/VesselMerge.cs:113` | `FALLÓ` (`Assert.Equal(0.7, merged.Integrity, 6)`, `DockingTests.cs:255`) | **Muerde** (la segunda aserción no mide nada) |
| 3 | `DockingTests.AVelocidadAlta_NoSeAcoplan` | `CanDock` rechaza con velocidad relativa mayor que `MaxRelativeSpeed` | `public const double MaxRelativeSpeed = double.PositiveInfinity;` en `src/Ors.Core/Physics/DockingRules.cs:22` | `FALLÓ` (`Assert.False(...)`, `DockingTests.cs:126`) | **Muerde** |
| 4 | `ControlSurfaceTests.SinDensidad_LaAletaNoGeneraPar` | Sin densidad no hay par; con densidad sí | `Atmosphere.DensityAtHeight` pasa a `return 0.0;` en `src/Ors.Core/World/CelestialBody.cs:41` (densidad atmosférica siempre cero) | `SIGUIÓ VERDE` (1 superada) | **No muerde la mitad atmosférica** (ver 4b) |
| 4b | `ControlSurfaceTests.SinDensidad_LaAletaNoGeneraPar` | La fórmula del par depende de la densidad | Se quitó `airDensity` de la guarda de `MinDensity` y del producto, `src/Ors.Core/Parts/ControlSurfaceRules.cs:159` y `:170` | `FALLÓ` (`Assert.Equal(0.0, Torque(...), 9)`, `ControlSurfaceTests.cs:68`) | **Muerde la fórmula** |
| 5 | `ControlSurfaceTests.ElParDeAletasPublicado_TieneElSignoDelEje` | El par publicado tiene el signo del eje | `* axis` pasa a `* -axis` en `src/Ors.Core/Parts/ControlSurfaceRules.cs:170` | `FALLÓ` (`Assert.True(expected > 0.0)`, `ControlSurfaceTests.cs:146`) | **Muerde** (la igualdad de magnitud es tautológica) |
| 6 | `BaseSaveTests.UnaNaveAnclada_ConservaElAnguloAlGuardarYCargar` | El ángulo guardado se restaura con la tolerancia declarada | `Angle = 0.0;` en `src/Ors.Core/Persistence/SaveGame.cs:362` (el campo se escribe con un valor fijo) | `FALLÓ` (`Assert.True(abs(loaded.Angle - Angle) < 1e-6)`, `BaseSaveTests.cs:128`) | **Muerde** |

Las filas 4 y 4b son la misma prueba con dos neutralizaciones distintas: la
sugerida para ese grupo (densidad del aire a cero) y una de control para
caracterizar dónde están sus dientes. La fila 4b no cambia el veredicto de la
prueba: lo delimita.

## Detalle por prueba

### 1. `FusionarNaves_SumaLaMasa` — muerde

**Regla declarada.** `VesselMerge.TryMerge` lleva las piezas del invitado al
anfitrión y la nave fusionada pesa la suma de las dos. La masa no se guarda en
un campo: `Vessel.TotalMass => DryMass + FuelMass` se deriva de las piezas
unidas (`Vessel.cs:73-79`).

**Mutación.** Después de `host.AddPart(...)` en `TryMerge` se agregó
`added.Attached = false;` (`VesselMerge.cs:70`): las piezas del invitado entran
desprendidas, así que cuentan para `Parts.Count` pero no para la masa.

**Resultado.** `FALLÓ` en `DockingTests.cs:171`, `Assert.Equal(expected,
host.TotalMass, 6)` ("Values are not within 6 decimal places"). La aserción de
cantidad de piezas (`:172`) siguió pasando: `Vessel.Parts` devuelve también las
desprendidas.

**Nota de método.** No sirve quitar `host.RecalculateMassProperties` de
`VesselMerge.cs:76`: `Vessel.AddPart` ya lo llama (`Vessel.cs:399`), así que la
masa quedaría correcta igual. Como la masa es derivada de "unida", el
desprendimiento es la neutralización mínima de esta regla.

**Propiedad de diseño que conviene conservar.** La prueba calcula `expected`
antes de fusionar (`DockingTests.cs:166`), con las dos naves separadas. Una
mutación global de masa (por ejemplo `CurrentMass` devolviendo cero) se
autoanula contra el propio `expected`; sólo la asimetría entre "lo que suma el
invitado" y "lo que espera la prueba" se detecta. Es la forma correcta de
escribir esta aserción.

### 2. `AlFusionar_LaIntegridadDelInvitadoSobrevive` — muerde

**Regla declarada.** En `CombineState`, la pieza nueva que nace entera recibe la
integridad del invitado: `target.Integrity = Min(target.Integrity,
source.Integrity)` (`VesselMerge.cs:113`). Una batería dañada no se repara por
acoplar.

**Mutación.** `target.Integrity = 1.0;` (`VesselMerge.cs:113`): la pieza copiada
nace intacta.

**Resultado.** `FALLÓ` en `DockingTests.cs:255`, `Assert.Equal(0.7,
merged.Integrity, 6)`: la copia de la batería del invitado (0.7) apareció con
1.0.

**Límite.** Dos aserciones de esta prueba son más débiles de lo que parecen:

- `Assert.Equal(0.4, host.Parts.Min(p => p.Integrity), 6)` (`:256`) mide la
  batería **original del anfitrión**, que la fusión nunca toca. Pasa con
  cualquier mutación que no repare los originales, incluida la de esta corrida.
- Como el destino de `AddPart` es siempre una pieza nueva con integridad 1.0,
  `Min` es indistinguible de "copiar la del origen". El `Min` sólo tendría
  efecto observable sobre un destino ya dañado, y la ruta pública de fusión no
  produce destinos dañados. La prueba fija "la pieza copiada no se repara", que
  es la regla útil, no "la menor de las dos", que es una defensa del código.

### 3. `AVelocidadAlta_NoSeAcoplan` — muerde

**Regla declarada.** `DockingRules.CanDock` corta con velocidad relativa mayor
que `MaxRelativeSpeed` (2 m/s) antes de evaluar ángulo y distancia
(`DockingRules.cs:47-52`), con motivo propio que nombra la velocidad.

**Mutación.** `MaxRelativeSpeed` pasa de `2.0` a `double.PositiveInfinity`
(`DockingRules.cs:22`).

**Resultado.** `FALLÓ` en `DockingTests.cs:126`, `Assert.False(DockingRules.CanDock(...))`.
Con el límite anulado, la misma geometría de la prueba (puertos enfrentados,
alineados y en contacto) acopla, así que la prueba aísla exactamente la
condición de velocidad: no depende de que la distancia o el ángulo fallen por
casualidad.

**Detalle.** El `Assert.Contains("velocidad", reason)` de la línea 127 no llegó a
ejecutarse en la corrida mutada. La mutación que rompe el motivo sin romper el
rechazo (por ejemplo cambiar el texto del rechazo) no la cubre esta prueba.

### 4. `SinDensidad_LaAletaNoGeneraPar` — muerde la fórmula, no la atmósfera

**Regla declarada.** La misma aleta con el mismo pedido de giro da par con
densidad y cero sin densidad; el cero lo pone la densidad, no la falta de aleta.
En el vacío el paso de física no cambia la velocidad angular.

**Mutación 4a (la del grupo: densidad del aire a cero).**
`Atmosphere.DensityAtHeight` pasa a `return 0.0;` (`CelestialBody.cs:41`), de
modo que `FlightSimulator.AirDensity` es cero en toda altitud.

**Resultado.** `SIGUIÓ VERDE` (1 superada).

La mutación es real y observable: con ella `ConDensidad_LaAletaGiraEnElSentidoPedido`
falla (se verificó aparte, es la prueba que ejercita la atmósfera de verdad).
Esta prueba no la ve porque:

- su mitad "con densidad" llama a `ControlSurfaceRules.Torque(vessel, 0.0002,
  speed, 1.0)` con la densidad **escrita a mano** (`ControlSurfaceTests.cs:70`),
  sin pasar por el simulador; y
- su mitad de vuelo es en el vacío (`:75-89`), donde el resultado correcto ya es
  cero.

O sea: la prueba fija que la función respeta el argumento `airDensity`, pero no
que el simulador le entregue la densidad de la atmósfera.

**Mutación 4b (control, la regla de la fórmula).** Se quitó `airDensity` de la
guarda de `MinDensity` (`ControlSurfaceRules.cs:159`) y del producto (`:170`),
que es "la aleta no depende del aire".

**Resultado.** `FALLÓ` en `ControlSurfaceTests.cs:68`, `Assert.Equal(0.0,
ControlSurfaceRules.Torque(vessel, 0.0, speed, 1.0), 9)`: la aleta aportaba par
sin aire.

**Hallazgo lateral que vale la pena anotar.** Quitar sólo el factor `airDensity`
del producto (`:170`) y dejar la guarda `!(airDensity > MinDensity)` **sigue
verde**: el umbral devuelve cero antes de multiplicar, así que el factor de
densidad del producto sólo es observable con densidad por encima de
`MinDensity`. Ahí no hay ninguna aserción de magnitud (ver prueba 5).

**Aserción que la volvería significativa.** Dentro de la misma prueba, cerrar el
circuito atmósfera→aleta con el simulador, que es lo que hoy falta:

`csharp
var air = InAtmosphere(WithFin);
air.TurnAxis = 1.0;
Assert.True(air.AirDensity > ControlSurfaceRules.MinDensity,
    "la altitud de la prueba tiene que quedar dentro de la atmosfera");
air.AdvancePhysics(FlightSimulator.MaxPhysicsStep);
Assert.True(air.ControlTorque > 0.0,
    "la densidad de la atmosfera tiene que llegar a la aleta");
`

Y, para que el umbral `MinDensity` no quede tapado por la aritmética, una
densidad apenas por debajo del umbral con velocidad enorme, donde el producto sí
sería distinto de cero:

`csharp
Assert.Equal(0.0,
    ControlSurfaceRules.Torque(vessel, ControlSurfaceRules.MinDensity * 0.1, 1e9, 1.0), 9);
`

### 5. `ElParDeAletasPublicado_TieneElSignoDelEje` — muerde, con un límite de magnitud

**Regla declarada.** El par que publica el simulador en un paso es el que la
regla calcula con la densidad y la velocidad de ese instante, y su signo sigue
al eje: positivo con eje positivo, negativo con eje negativo, mismo módulo.

**Mutación 5a (la del grupo: signo del par invertido).** `* axis` pasa a
`* -axis` en `ControlSurfaceRules.cs:170`.

**Resultado.** `FALLÓ` en `ControlSurfaceTests.cs:146`,
`Assert.True(expected > 0.0, "con densidad y velocidad la aleta tiene que
aportar par")`. El fallo lo provoca la guarda del signo: `expected` se calcula
en la línea 144 con la misma función mutada, así que llega negativo.

**Mutación 5b (control, en el cableado).** `ControlTorque = -controlTorque;` en
`FlightSimulator.cs:438`.

**Resultado.** `FALLÓ` en `ControlSurfaceTests.cs:147`,
`Assert.Equal(expected, positive.ControlTorque, 9)`. La igualdad sí atrapa una
inversión de signo entre la regla y lo publicado.

**Límite (esta prueba no mide magnitud).**

- `expected` se calcula con la misma función que se está probando: es una
  tautología para todo error de la fórmula. Una aleta que ignore la densidad,
  que use `v` en lugar de `v²`, o que use otra área, coeficiente o brazo sigue
  verde.
- La aserción de antisimetría (`Assert.Equal(-positive.ControlTorque,
  negative.ControlTorque, 9)`, `:156`) se cumple bajo cualquier inversión global
  de signo: no agrega información.
- El único control externo del signo es `positive.ControlTorque > 0.0` (`:148`),
  independiente de la función, y las de `ConDensidad_LaAletaGiraEnElSentidoPedido`
  sobre la velocidad angular.

Ninguna prueba del archivo fija la magnitud del par. Si se quiere cerrar ese
flanco, la aserción tiene que salir de la función:

`csharp
// 0,5 * C_L * ancho * alto * brazo * densidad * v^2, con numeros explicitos.
PartInstance fin = positive.Vessel.Parts.Single(p => p.Definition.Id == "fin_small");
double area = fin.Definition.Width * fin.Definition.Height;
double esperadoMano = 0.5 * ControlSurfaceRules.LiftCoefficient * area
                     * ControlSurfaceRules.PressureArm * density * speed * speed;
Assert.Equal(esperadoMano, positive.ControlTorque, 9);

// O bien, sin repetir constantes: duplicar la velocidad cuadruplica el par.
Assert.Equal(4.0 * positive.ControlTorque,
    ControlSurfaceRules.Torque(positive.Vessel, density, 2.0 * speed, 1.0), 6);
`

### 6. `UnaNaveAnclada_ConservaElAnguloAlGuardarYCargar` — muerde

**Por qué esta y no la otra.** `BaseSaveTests.UnaNaveAnclada_SeGuardaAncladaYSeCargaAnclada`
es la prueba insignia del archivo, pero ya está auditada como caso 3 de
`PRUEBAS-DIENTES-BASES.md` (mutación de escritura en `SaveGame.cs:369`, `FALLÓ`
en la línea 81). La del ángulo es la que fija que **un valor concreto** de un
campo sobrevive la ida y vuelta: usa un ángulo distinto de cero (0.375, elegido
para que una actitud perdida no pase inadvertida), una tolerancia explícita de
1e-6 y comprueba la actitud antes de guardar, así que el fallo no puede venir de
la construcción de la nave.

**Regla declarada.** `SaveGameService.Capture` vuelca el ángulo del cuerpo
(`SaveGame.cs:362`) y `Load` lo restaura en `RestoreState` (`:543-549`).

**Mutación.** `Angle = 0.0;` en `SaveGame.cs:362`: el campo se escribe con un
valor fijo.

**Resultado.** `FALLÓ` en `BaseSaveTests.cs:128`,
`Assert.True(Math.Abs(loaded.RigidBody.Angle - Angle) < 1e-6, "el ángulo
cargado (...) no coincide con 0.375")`.

**Corroboración (control, fuera de la tabla).** Con la prueba insignia se
mutiló también la restauración: `vessel.IsAnchored = false;` en
`SaveGame.cs:534` → `FALLÓ` en `BaseSaveTests.cs:91`. El campo `IsAnchored`
está cubierto en las dos direcciones entre las dos auditorías: escritura en
`PRUEBAS-DIENTES-BASES.md`, restauración acá.

## Límites de esta auditoría

- Las mutaciones se aplicaron de a una, sobre el árbol de trabajo y sin tocar
  aserciones. Una regla neutralizada por mutaciones que se compensan entre sí no
  se detecta con este método.
- La prueba 4 se ejecutó con dos mutaciones porque la sugerida para el grupo
  (densidad del aire a cero) no es la neutralización de la fórmula, sino la del
  modelo atmosférico, y las dos dicen cosas distintas sobre los dientes.
- No se corrió la suite completa por indicación del encargo: sólo las pruebas
  filtradas, más las dos corridas de control (4b y 5b) y las corroboraciones de
  la 4 y la 6.
- En esta tanda no se arregló ninguna prueba; las aserciones propuestas quedan
  como propuesta.

## Cómo reproducir

`powershell
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj `
  --filter "FullyQualifiedName~FusionarNaves_SumaLaMasa"
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj `
  --filter "FullyQualifiedName~AlFusionar_LaIntegridadDelInvitadoSobrevive"
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj `
  --filter "FullyQualifiedName~AVelocidadAlta_NoSeAcoplan"
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj `
  --filter "FullyQualifiedName~SinDensidad_LaAletaNoGeneraPar"
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj `
  --filter "FullyQualifiedName~ElParDeAletasPublicado_TieneElSignoDelEje"
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj `
  --filter "FullyQualifiedName~UnaNaveAnclada_ConservaElAnguloAlGuardarYCargar"
`

## Estado del árbol

`src/` quedó **idéntico** al de partida.

- Ámbito: los 87 archivos `.cs` de `src/` (sin contar `bin/` ni `obj/`, que
  están en `.gitignore` y son salida de la compilación).
- Huella agregada: SHA-256 de la lista ordenada de los SHA-256 individuales
  `b08b291021227fb8bbede6cf361a795a2f1c2b1f5765bcb9a7aae16e5ff66933`,
  calculada antes de la primera mutación y después de la última restauración.
  Coincide en las dos mediciones.

Archivos que se mutaron y se restauraron, con su hash completo final (idéntico
al inicial):

`
87a82fee504a6c22186abb1ee475325d13edf00bd88248250c18fbf0c7dc10ab  src/Ors.Core/Physics/VesselMerge.cs
ee4d1cdad1ccae811bd9fae57352f3fdd3a910a663c24fcbf45c5186be09abf9  src/Ors.Core/Physics/DockingRules.cs
aec1a3928a8b0e9f7e2c34ecc1128ac642efc9e439a3787ca69b8861b98586c1  src/Ors.Core/Parts/ControlSurfaceRules.cs
ec6f496fb71400974a4639744210b25024c087a83aa466c13284a38905948e87  src/Ors.Core/World/CelestialBody.cs
660b26daa248cf9cdf12c5a553cc99460ee851dff1b0b20a1e89350d2701e287  src/Ors.Core/Physics/FlightSimulator.cs
12ddaa476925fdc00f26250b3eba52d1cc6ba76277bad48479050810566ce913  src/Ors.Core/Persistence/SaveGame.cs
`

La compilación creó `bin/` y `obj/` bajo `src/` y `tests/`; son artefactos
ignorados por `.gitignore` y no forman parte del árbol de fuentes.

## Key Learnings

- **La masa de una nave es derivada, no almacenada.** `TotalMass` sale de las
  piezas unidas, así que la fusión no "suma masa": agrega piezas unidas. La
  mutación tiene que atacar esa condición, no un recálculo, porque `AddPart` ya
  recalcula.
- **Una prueba puede calcular su valor esperado antes del cambio y quedar
  blindada.** `FusionarNaves_SumaLaMasa` toma `expected` con las naves
  separadas; eso hace que cualquier mutación global de masa se autoanule y sólo
  la asimetría se detecte. Es el patrón que conviene copiar.
- **Comparar contra la misma función no es comparar.** `ElParDeAletasPublicado`
  calcula `expected` con `ControlSurfaceRules.Torque`; el signo se atrapa
  (porque el test exige que sea positivo) pero ningún error de magnitud cae. El
  archivo entero de superficies de control no fija ni una magnitud.
- **El umbral tapa al factor.** `MinDensity` devuelve cero antes de multiplicar,
  así que quitar `airDensity` del producto no rompe ninguna prueba: el factor de
  densidad sólo es observable por encima del umbral, donde no hay aserciones de
  magnitud.
- **Una prueba de unidad del argumento no prueba el cableado.** Pasar `0.0002`
  a mano demuestra que la función respeta la densidad; no demuestra que el
  simulador se la entregue. La mitad atmosférica de la regla quedó sin cubrir y
  la cubre otra prueba del mismo archivo, no ésta.
- **`Min` sobre un destino siempre nuevo es "copiar".** La integridad fusionada
  no puede distinguir "la menor de las dos" de "la del invitado" porque el
  destino nace entero; la aserción del mínimo sobre las piezas del anfitrión
  mide la pieza original, no la fusión.
- **El guardado se audita por las dos puntas.** La escritura de un campo y su
  restauración son mutaciones distintas: `PRUEBAS-DIENTES-BASES.md` cubrió la
  escritura de `IsAnchored`; acá se verificó su restauración y el roundtrip de
  `Angle`. Un campo puede escribirse bien y cargarse con un valor fijo.
