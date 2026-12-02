# Ítem 344 — el régimen del anillo de gravedad

Mecanismo real, medido: la rampa avanza **0,5 s de simulación por toque**
(`ActivationZone.cs:142` sobre `ArtificialGravity.cs:38` y `:192`), o sea 5 % del
objetivo por toque. **20 toques** llegan a los 9,80 m/s² del borde; el 21 sólo
cierra 1 ULP y cuesta 2 unidades más. Nada más mueve la rampa: `ArtificialGravity.Spin`
tiene un único llamador de producción (`ActivationZone.cs:536`) y el paso de vuelo
no lo invoca, así que **sin toques el giro se congela**: cinco toques y 60 s de
vuelo dejan la misma ω (25 % de la rampa). Tampoco hay forma de detenerlo: la zona
sólo pide más giro (`ActivationZone.cs:526-544`).

La referencia avanza **con el tiempo**: `Update` corre cada cuadro
(`el modulo de gravedad artificial.cs:38`), suaviza con `SmoothDamp(..., accelerationTime)` (`:58`)
y acumula `rotationY += currentAngularSpeed * Time.deltaTime` (`:59-60`), con
`accelerationTime = 2f` (`:10`); `Toggle` (`:24-36`) arranca o frena con una sola
pulsación.

**Decisión: (a).** El mecanismo está mal y el arreglo toca física, así que se
propone el ítem y no se implementa. `docs/MANUAL.md:449` queda intacta a propósito:
escribir «20 toques» documentaría el mecanismo que el ítem reemplaza. Es la única
línea del manual que repite «10 s».

## Propuesta de ítem

1. `Physics/ArtificialGravity.cs`: exponer `Advance(sim, dt)` y llamarlo desde
   `FlightSimulator.StepOnce` (`FlightSimulator.cs:461`, junto a `UpdatePower`),
   para que la rampa avance con el paso y no con el clic.
2. `Parts/ActivationZone.cs`: `TrySpinGravityRing` pasa a alternar (arrancar /
   frenar) y desaparece `GravityRingStepSeconds` (`:142`). Hoy no hay parada.
3. Balance: `SpinUpSeconds = 10` (`ArtificialGravity.cs:38`) contra los 2 s del
   original (`el modulo de gravedad artificial.cs:10`); decidir si se conserva como perilla propia
   (`analisis/PROCEDENCIA.md:134`).
4. Pruebas: `ArtificialGravityTests.cs:151-182` y el bucle de 40 toques de
   `GravityRingTests.cs:113` fijan «toque = 0,5 s». Reemplazar por: una activación
   más N segundos de pasos llega al objetivo, sin pasos no avanza, la segunda
   activación frena.
5. Después del arreglo, el texto de `docs/MANUAL.md:449`:
   «...al activarlo con `Alt + clic`; consume 4 u/s mientras acelera y tarda 10 s
   en llegar a régimen; otro `Alt + clic` lo detiene.»

## Evidencia

`text
src/Ors.Core/Parts/ActivationZone.cs:142     private const double GravityRingStepSeconds = 0.5;
src/Ors.Core/Parts/ActivationZone.cs:536-540 ArtificialGravity.Spin(simulator, GravityRingGravity, GravityRingRadius(part.Definition), GravityRingStepSeconds);
src/Ors.Core/Physics/ArtificialGravity.cs:38 public const double SpinUpSeconds = 10.0;
src/Ors.Core/Physics/ArtificialGravity.cs:192-193 double maxStep = target / SpinUpSeconds * deltaTime;  double step = System.Math.Min(remaining, maxStep);
src/Ors.Core/Physics/FlightSimulator.cs:461  _vessel.UpdatePower(dt);            (el paso no llama a Spin)
Select-String -Path src\**\*.cs -Pattern "ArtificialGravity\."  ->  en producción sólo ActivationZone.cs:531 y:536.
\InterplanetaryModule\el modulo de gravedad artificial.cs:10   public float accelerationTime = 2f;
\InterplanetaryModule\el modulo de gravedad artificial.cs:58   currentAngularSpeed = Mathf.SmoothDamp(currentAngularSpeed, target, ref angularVelocity, accelerationTime);
\InterplanetaryModule\el modulo de gravedad artificial.cs:59-60 float num2 = currentAngularSpeed * Time.deltaTime;  rotationY += num2;
\InterplanetaryModule\el modulo de gravedad artificial.cs:24-36 public void Toggle / isRotating / stopping

dotnet test --filter "FullyQualifiedName~GravityRing|FullyQualifiedName~ArtificialGravity|FullyQualifiedName~Activation"
  -> Correctas! - Con error: 0, Superado: 12, Omitido: 0, Total: 12, Duración: 384 ms

Medición (consola propia en %TEMP%, camino ActivationZones.TryActivate):
  toque 1: omega=0,11067971810589328 delta=0,11067971810589328 bateria=118
  toque 20: omega=2,2135943621178646 delta=0,11067971810589317 bateria=80
  toque 21: omega=2,2135943621178655 delta=8,881784197001252E-16 bateria=78
  toques_a_regimen=21  objetivo=2,2135943621178655
  tras_5_toques: omega=0,5533985905294664
  tras_60_s_de_vuelo_sin_toques: omega=0,5533985905294664 modo=Physics
  rampa_congelada=SI  fraccion_de_rampa=0,25
`

## Key Learnings

- Un toque no es tiempo: la rampa de ORS es un contador de clics disfrazado de
  rampa temporal, y el jugador que espera no ve nada moverse.
- La referencia usa `Time.deltaTime` en `Update` y un `Toggle`: una pulsación
  arranca, otra frena. ORS no tiene parada posible.
- El número del manual (10 s) coincide con la constante interna por casualidad de
  diseño, no con lo que el jugador experimenta: 20 clics.
