# ARQUITECTURA.md

Producto: **Orbital Rocket Simulator (ORS)** — *Build. Launch. Explore.*

## Principio rector

**La simulación no puede depender del motor gráfico.** Si la física viviera
dentro de `MonoBehaviour`, verificarla exigiría abrir el juego y mirar. Con el
núcleo separado, la física se verifica con `dotnet test` en 160 ms.

De ahí la división en dos capas con una única dirección de dependencia:

`
┌──────────────────────────────────────────────┐
│  Ors.Game (Godot 4 + C#)                     │  presentación
│  escenas, cámara, input, HUD, audio, menús    │
└───────────────────┬──────────────────────────┘
                    │ usa
                    ▼
┌──────────────────────────────────────────────┐
│  Ors.Core (.NET 8, sin motor)                │  dominio
│  Numerics · Orbital · World · Parts · Physics │
└──────────────────────────────────────────────┘
`

`Ors.Core` no referencia Godot. Godot referencia `Ors.Core`. Nunca al revés.

Módulos: `Numerics`, `Orbital`, `World`, `Parts`, `Physics`, `Career`, `Crew`,
`Challenges`, `Tutorials`, `Persistence`, `Settings`, `Audio`, `Telemetry`,
`Text`. El diagrama de arriba muestra sólo el camino de la simulación; el resto
son mecánicas y servicios que la capa de juego consume (progresión de carrera,
tripulación, desafíos, tutoriales, guardado, preferencias, sonido, historial y
traducciones).

## Módulos del núcleo

### `Numerics`

`Vec2d` es un `readonly struct` de dos `double` con operadores, producto escalar
y vectorial, rotación y normalización. `MathUtil` concentra ángulos, `Lerp`,
`SmoothStep` y la constante `G0 = 9.8`.

**Por qué `double`**: el sistema solar del juego abarca 3·10¹¹ m. En `float`
(24 bits de mantisa) un objeto a esa distancia tiene una resolución de unos
20 000 m: la nave temblaría y las órbitas se degradarían. `double` da resolución
submilimétrica a esa escala.

### `Orbital`

- `KeplerSolver`: geometría de cónicas y resolución de la ecuación de Kepler.
  Tres métodos según excentricidad: punto fijo con semilla de tercer orden para
  `e < 0.8`, método de Danby para `e ≥ 0.8` y Newton hiperbólico para `e ≥ 1`.
  Usar Newton puro cerca de `e = 1` diverge.
- `ConicOrbit`: la cónica concreta. Se construye desde un estado
  posición/velocidad (`TryCreate`) o desde elementos clásicos (`FromElements`).
  Propaga con `PositionAt(t)` y `VelocityAt(t)`.
- `OrbitalState`: posición, velocidad y tiempo relativos al cuerpo central.

Esta es la pieza que permite acelerar el tiempo sin integrar: en modo rieles la
nave salta de estado sin calcular fuerzas.

### `World`

- `CelestialBody`: radio, gravedad superficial, `μ = g·r²`, esfera de influencia,
  atmósfera, rotación y radios de corte de tiempo acelerado.
- `AtmosphereModel`: densidad exponencial que llega exactamente a cero en el
  borde superior, para que no haya discontinuidad al salir.
- `SolarSystem`: jerarquía, validación de raíz única, resolución de la esfera de
  influencia que gobierna una posición, y caché de generadores de terreno.
- `DefaultSolarSystem`: los 40 cuerpos con sus datos de referencia.
- `TerrainGenerator`: ruido de valor determinista con semilla derivada del nombre
  del cuerpo. Mismo cuerpo, mismo terreno, siempre.
- `TerrainChunks`: recorta el terreno en tramos alineados a una grilla angular
  común, con muestreo e interpolación cuyos bordes coinciden bit a bit entre
  tramos contiguos, y un cache LRU de capacidad fija. Es lo que permite dibujar
  el suelo por partes sin volver a muestrear el generador en cada fotograma.

### `Parts`

- `PartDefinition`: record inmutable con la ficha de una pieza.
- `PartCatalog`: catálogo con búsqueda por id sin distinguir mayúsculas.
- `PartInstance`: pieza colocada, con combustible, estado de motor, gimbal,
  paracaídas y etapa.
- `Vessel`: masa total, centro de masa, inercia por teorema de ejes paralelos,
  agrupación en etapas, empuje, ISP efectivo, consumo y delta-v.
- `VesselStage`: conjunto de piezas que se descarta de una vez.
- `BoosterRules`: propulsor sólido. La ignición es única e irreversible (el
  acelerador no lo apaga), entrega empuje pleno sin modular y la carga se
  consume a ritmo constante hasta agotarse.
- `TractionRules`: rodadura de la rueda. Sólo tracciona con contacto con el
  suelo y es eléctrica (exige batería y gasta por segundo); no hay patinaje ni
  eje que gire el vehículo: el piloto pide una intensidad y la rueda entrega una
  tracción disponible. **La tracción es fricción, no un empuje fijo**: el
  coeficiente de la rueda (μ = 1, `TractionRules.cs:71`) por la carga que lleva
  encima, con el peso de la nave repartido por igual entre las ruedas unidas
  (`WheelLoad`, `TractionRules.cs:177`). De ahí salen dos consecuencias
  buscadas: una nave pesada arrastra más que una liviana con la misma rueda, y
  la misma rueda rinde menos donde la gravedad es menor. La **pendiente** entra
  en el paso de rodadura como componente tangencial de la gravedad
  (`SlopeAcceleration`, `TractionRules.cs:141`, aplicada en
  `FlightSimulator.cs:829-833`): subir cuesta arriba cuesta más que el llano y
  bajarla rinde más. Con el mando en cero el freno estático de la rueda sostiene
  cualquier pendiente cuya componente de gravedad no le gane (`RollingBrake`,
  `TractionRules.cs:118`, `FlightSimulator.cs:839-845`), y la velocidad de
  rodadura tiene **tope de 20 m/s** (`MaxRollingSpeed`, `TractionRules.cs:100`,
  aplicado en `FlightSimulator.cs:847`).
- `FuelPipeRules`: la tubería de combustible. Hoy sólo desempata el orden del
  drenaje: la lista de tanques ya incluye todo tanque unido, así que la pieza no
  extiende el alcance. Volverla obligatoria entre etapas exige estrechar la
  conectividad y es una decisión de producto no tomada (`TODO.md`, ítem 52).
- `AbortRules`: sistema de escape y aborto. Apaga los motores de la etapa
  activa, separa la cápsula de lo que queda debajo, se lleva la torre con los
  escombros e informa el impulso de escape que gana lo que sigue volando.
- `BalloonRules`: globo aerostático. La sustentación depende de la densidad del
  aire y del volumen desalojado (Arquímedes), no de la velocidad; una reserva
  de gas medida en segundos se agota mientras sustenta y el globo puede
  plegarse y volver a inflarse.
- `ControlSurfaceRules`: aleta aerodinámica. Genera par proporcional a la
  densidad y al cuadrado de la velocidad, en el sentido del eje de giro, y nada
  en el vacío ni sin control.

**Regla de responsabilidad del combustible**: un motor no tiene tanque. La pieza
decide si empuja según su estado (`EngineOn`, `Definition.IsEngine`); la nave
decide si hay combustible en la etapa activa. Mezclar ambas cosas produjo el
error de que ningún motor empujaba nunca.

### `Physics`

- `RigidBody2D`: integrador de Euler semi-implícito. Acepta fuerza en el centro
  de masa y fuerza en un punto (que además genera torque).
- `DragModel`: `F = 1.5·A·v²·ρ` contra el vector velocidad. El área total la
  comparte con la velocidad terminal:
  `EffectiveArea = área + área de paracaídas · 12 · máx(multiplicador de la
  atmósfera, 0)`. La terminal resuelve `v = √(m·g / (1.5·A·ρ))` con esa misma
  área, así que aplica el multiplicador de paracaídas del cuerpo. La temperatura
  la calcula `ThermalModel`, que es la única fuente de calor; el modelo de
  arrastre no la duplica.
- `ThermalModel`: única fuente de calor de la nave. Calienta con `HeatingTau` de
  4 s y enfría con `CoolingTau` de 30 s más el término disipativo de la referencia,
  `10 + 1 %` por segundo. Fuera de la atmósfera no hay aire que se lleve el
  calor, pero la pieza igual se enfría: irradia con `VacuumCoolingTau` de 150 s
  en una exponencial pura (`CoolInVacuum`, `ThermalModel.cs:66` y `:291`). Esa
  rama exige densidad cero y corre después del bloque atmosférico en
  `FlightSimulator.StepOnce` (`FlightSimulator.cs:486-495`), así que en el aire
  la curva es la del modelo de calor y el enfriamiento no se cuenta dos veces
  (`EnLaAtmosfera_ElEnfriamientoNoSeCuentaDosVeces`).
- `ParachuteRules`: reglas de despliegue y apertura. Rechaza desplegar sin
  atmósfera suficiente, por encima de 250 m/s, por debajo de 3 m/s, con la nave
  destruida o apoyada. Ya desplegado, el paracaídas queda a media apertura (una
  fracción del área) hasta bajar del 20 % de la altura máxima de despliegue,
  multiplicada por el factor de la atmósfera; ahí aporta el área completa. El
  área que aporta es la que consume `DragModel`.
- `TimeWarpController`: escalera de física (1×, 2×, 3×, 5×) y escalera de rieles
  (1, 5, 25 × 100ⁿ). En rieles no se calculan fuerzas.
- `FlightSimulator`: une nave, cuerpo, cuerpo rígido y reglas de tiempo. Modos
  `Physics`, `OnRails`, `Landed`, `Destroyed`. Detecta transición de esfera de
  influencia, aterrizaje y destrucción.
- `BaseRules`: base planetaria. Una base no es un objeto nuevo del mundo: es la
  misma nave apoyada en el suelo (`FlightMode.Landed`), con un módulo
  `base_core_*` de categoría `Utility` (`PartCatalog.cs:615`) unido e intacto y
  la bandera `Vessel.IsAnchored` (`Vessel.cs:70`) encendida. La unidad resuelve
  el anclaje (`CanAnchor`, `Anchor`, `Release`,
  `BaseRules.cs:113,165,185`), el servicio por cercanía a cinco metros
  (`CanServe`, `BaseRules.cs:228`) y la reparación con la batería de la base
  (`Repair`, `BaseRules.cs:369`). El servicio es por cercanía y no un puerto de
  atraque porque `DockingRules` exige los ejes a π y dos naves apoyadas y
  derechas nunca lo cumplen (`BaseRules.cs:43-46`).

  **Lo que no hace**: no conduce el bucle de simulación. Nada en
  `FlightSimulator` lee `IsAnchored`; anclar no congela, no mueve y no consume
  nada, y la base sólo atiende cuando la capa de juego llama. **Quién lo llama
  hoy**: `ActivationZones` por el Alt+clic de la escena —anclar, soltar,
  reabastecer y reparar— (`Parts/ActivationZone.cs:264-283,499,512,541` desde
  `game/Scripts/Main.cs:389,655-658`). La **reparación sí tiene llamador**:
  `ActivationZone.TryRepairFromBase` (`Parts/ActivationZone.cs:665`) llama a
  `BaseRules.Repair` (`:685`), despachado en `ActivationZone.cs:426` para la
  acción `RepairFromBase` que ofrece `:335`. Corregido el 1/12/2026 (ítem 586):
  esta página declaraba la reparación sin llamador.
- `DockedTransfer`: trasvase de recurso entre dos naves. La cuenta vive en una
  sola primitiva, `Move` (`DockedTransfer.cs:77`): elige un tanque de origen y
  uno de destino, calcula antes de mutar y **recalcula la masa, el centro de
  masa y la inercia de las dos naves** (`DockedTransfer.cs:128-129`).
  `TryTransfer` (`DockedTransfer.cs:28`) es la guarda de atraque más la
  primitiva, y `BaseRules.Refuel` (`BaseRules.cs:302`) es la guarda de servicio
  más la misma primitiva. Se extrajo para evitar una segunda cuenta de masa: la
  copia que se olvide del recálculo deja una nave volando con la masa vieja
  (`DockedTransfer.cs:8-14`). `Move` no valida atraque, distancia, cuerpo ni
  servicio; esa guarda es del llamador.
- `AscentGuidance`: piloto automático de inserción orbital.

### `Career`

- `DifficultyPreset`: preset de dificultad que escala ISP, masas secas, calor y
  paracaídas. No modifica el catálogo: devuelve copias escaladas. Las escalas
  del sistema y de la atmósfera se aplican al construir el sistema. Algunos
  cuerpos reemplazan la escala global con overrides propios de radio y gravedad;
  sólo Difícil y Realista los usan.
- `CareerRules`, `UpgradeRules`, `UpgradeTree`: economía de carrera, compra de
  piezas y mejoras del editor.

### `Crew`

- `EvaRules`: salida y regreso por la escotilla y actividad extravehicular.
  Afuera el tripulante cae con la gravedad del cuerpo, se apoya en la superficie
  en vez de atravesarla, se empuja con la mochila (aceleración fija y consumo
  por segundo) y gira con ella (par con tope de velocidad angular y
  amortiguación). Empuje y giro salen del mismo tanque y no descuentan
  combustible de la nave.
- `CrewControl`, `CrewRoster`, `CrewMember`: control tripulado, plantel y estado
  de cada tripulante.

## Flujo de un paso de simulación

`
Update(dt)                         [capa Godot]
  │
  ├─ leer input del jugador ──> sim.Throttle, sim.TurnAxis
  │
  ├─ sim.Advance(dt)               [Ors.Core]
  │    │
  │    ├─ dt_sim = dt * Warp.Speed
  │    │
  │    ├─ si Warp.IsPhysicsMode:
  │    │    ├─ partir dt_sim en subpasos de 0.05 s
  │    │    └─ por subpaso:
  │    │         ├─ g = body.GravityAt(position)
  │    │         ├─ vessel.ApplyThrust(body, throttle, turn)
  │    │         ├─ vessel.ApplyReactionControl(body, turn, authority)
  │    │         ├─ drag = DragModel.Compute(v_rel, ρ, área,
  │    │         │         ParachuteRules.EffectiveDeployedArea,
  │    │         │         multiplicador de paracaídas de la atmósfera)
  │    │         ├─ body.Step(dt, g)        (Euler semi-implícito)
  │    │         ├─ vessel.ConsumeFuel(throttle, dt)
  │    │         ├─ ¿fuera de SOI? -> EnterSphereOfInfluence
  │    │         └─ ¿radio < superficie? -> aterrizaje o destrucción
  │    │
  │    └─ si no: AdvanceOnRails -> ConicOrbit.StateAt(t)
  │
  └─ render: nave, terreno, HUD
`

## Capa de presentación (`Ors.Game`)

`Ors.Game` es la escena Godot 4 (`Godot.NET.Sdk/4.7.2`) y referencia a
`Ors.Core`; el núcleo no la conoce. Cada script hace una cosa:

- `Main`: escena de vuelo. Construye el sistema, elige la nave y conecta el
  bucle de Godot con `FlightSimulator`; la entrada discreta va por eventos y el
  acelerador y el giro se leen cada fotograma.
- `Menu`: menú principal; único lugar desde el que se elige qué hacer.
- `Editor`: editor de cohetes sobre rejilla de un metro; delega la validación en
  `PartStructure`.
- `Hud`: telemetría y ayuda de controles; sólo lee del simulador.
- `WorldRenderer`: dibuja el mundo de vuelo y el mapa orbital en coordenadas de
  pantalla calculadas con doble precisión, sin delegar la transformación a la
  cámara.
- `PauseMenu`: pausa en vuelo y ofrece continuar, guardar, cargar, volver al
  editor o al menú.
- `SettingsPanel`: volumen, silencio, límite de tiempo acelerado y dificultad
  térmica; cada control guarda al moverse.
- `DifficultySelector`: selector de dificultad del menú; el editor escala cada
  pieza con el preset elegido.
- `UpgradeShop`: tienda de mejoras del editor; pregunta a `UpgradeTree` y
  `UpgradeRules` y no decide nada por su cuenta.
- `AudioSystem`: sonidos sintetizados en memoria; el motor sigue al acelerador.
- `PartColors`: colores por categoría para que editor y vuelo coincidan.
- `DemoRocket`: cohete de ejemplo de dos etapas, compartido por la partida
  rápida y el autotest.
- `GameFlow`: estado estático que sobrevive al cambio de escena (nave
  construida, decisión de cargar partida y rutas de guardado).
- `SandboxPanel`: pantalla de trucos en vuelo, abierta desde la pausa; cinco
  casillas y el relleno de tanques, sin conocer el mundo ni el simulador, porque
  avisa por eventos y el estado vive en la partida (`SandboxOptions`).
- `Hub`: hub de carrera; lee `carrera.json`, `mejoras.json` y `desafios.json` por
  las mismas puertas que el resto del juego y no escribe ninguno.
- `SelfTest`: verificación headless desde la línea de comandos; despacha veinticuatro de
  los veintisiete autotests de escena. Los otros tres viven en `Menu.cs`
  (`--menu-test`), `Editor.cs` (`--editor-test`) y `Hub.cs` (`--hub-test`).

## Modelo de unidades

| Magnitud | Unidad | Conversión |
| --- | --- | --- |
| Longitud | metro | — |
| Masa | tonelada | — |
| Empuje | tonelada-fuerza | fuerza [kN] = empuje × 9.8 |
| ISP | segundo | velocidad de escape efectiva = ISP × 9.8 |
| Gravedad | m/s² | — |
| μ | m³/s² | μ = g_superficie · radio² |

Con masa en toneladas y fuerza en kN, la aceleración en m/s² sale directamente
de `F/m`, sin factores de 1000. Δv = ISP · 9.8 · ln(m₀/m₁). La relación
empuje-peso es `empuje / masa` porque ambos están en toneladas.

## Cifras verificadas

| Dato | Valor | Comando |
| --- | --- | --- |
| Casos de prueba | 1193 casos en 158 suites | `dotnet test --list-tests` (1193 líneas de caso; 158 clases de prueba); la corrida cierra en `Superado: 1193, Omitido: 0, Total: 1193` |
| Piezas del catálogo | 30 | `(Select-String -Path src\Ors.Core\Parts\PartCatalog.cs -Pattern 'Id = "').Count` da 30; el autotest de editor compara la paleta contra ese mismo `PartCatalog.All.Count` |
| Autotests de escena | 28 | `Select-String -Path game\Scripts\*.cs -Pattern '"--[a-z0-9-]+"' -AllMatches` da 30 coincidencias y lista 29 banderas únicas: veinticinco escenas en `SelfTest.cs` (`--autotest`, `--node-test`, `--band-test`, `--transfer-test`, `--burn-test`, `--abort-test`, `--eva-test`, `--moon-test`, `--system-test`, `--mixed-test`, `--design-test`, `--career-test`, `--hud-test`, `--base-test`, `--save-test`, `--fleet-test`, `--revert-test`, `--perf-test`, `--mar-test`, `--teleport-test`, `--click-test`, `--pause-test`, `--color-test`, `--world-test`, `--f9-test`), `--perfil` en `SelfTest.World.cs`, que no es una escena sino el modificador que le dice a `--perf-test` que el presupuesto de tiempos decide, `--menu-test` en `Menu.cs`, `--editor-test` en `Editor.cs`, que aparece en dos líneas, y `--hub-test` en `Hub.cs`; por eso el conteo bruto da 30 |

## Decisiones y sus motivos

| Decisión | Motivo |
| --- | --- |
| Núcleo sin Godot | Verificable con `dotnet test`; portable a otro motor |
| `double` en todo el núcleo | Precisión a escala de 10¹¹ m |
| Euler semi-implícito | Es lo que usa la referencia; conserva energía mejor que el explícito |
| Kepler en rieles | Permite 10⁶× sin costo de CPU |
| Terreno procedural determinista | Sin assets externos y reproducible en pruebas |
| Catálogo como datos inmutables | Balance ajustable sin tocar física |
