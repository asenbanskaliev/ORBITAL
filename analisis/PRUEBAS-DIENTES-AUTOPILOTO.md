# Pruebas con dientes — autopiloto de transferencia

Ítem 388. `TransferAutopilot` tenía 290 líneas y ninguna prueba del núcleo que
nombrara el tipo: su única cobertura era la escena (`SelfTest.Flight.cs`, tecla
`G`). Se inventariaron sus ramas, se mutaron una por una y se escribió la suite
`TransferAutopilotTests` con el plan de `TransferPlanner` y pasos del simulador,
sin Godot.

`src/` quedó idéntico: el hash agregado antes de la primera mutación y después
de la última reversión es el mismo. La suite pasó de 770 a 787 pruebas; las 17
nuevas son de este ítem.

`text
status: completed
summary: Se auditó por mutación cada rama de TransferAutopilot y se agregó la suite del núcleo que la fija. Las 25 mutaciones con diente tienen su rojo literal; tres ramas se declaran equivalentes con su corrida en verde y el motivo.
files_changed:
  - tests/Ors.Core.Tests/TransferAutopilotTests.cs: suite nueva, 17 pruebas del autopiloto de transferencia
  - analisis/PRUEBAS-DIENTES-AUTOPILOTO.md: este informe
evidencia:
  - dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj: "Correctas! - Con error: 0, Superado: 787, Omitido: 0, Total: 787, Duración: 1 s"
  - SHA-256 agregado de src/**/*.cs (96 archivos, Get-FileHash por archivo y hash de la lista ordenada): 8a4e304443c18c279807059d3904d8c3232977910e7140f18003fa40a53921b8, antes y después
  - dotnet build src/Ors.Core/Ors.Core.csproj --no-incremental: "0 Errores"; Ors.Core.dll = 4959b8aa962c88f733cf28c1e1b78e36fa324b56baadb96740870be637544be9
  - src/Ors.Core/Physics/TransferAutopilot.cs:67: plazo = ventana + 3 x transferencia + 3600 s
  - src/Ors.Core/Physics/TransferAutopilot.cs:109: la llegada es sim.CurrentBody == _target
  - src/Ors.Core/Physics/TransferAutopilot.cs:186-189: la fase publica solo refleja la quema en espera y salida
  - src/Ors.Core/Physics/TransferAutopilot.cs:208-212: orbita cerrada al llegar = Done
  - src/Ors.Core/Physics/TransferAutopilot.cs:219-231: quema de periapsis = Targeting
  - src/Ors.Core/Physics/TransferAutopilot.cs:233: sin quema de periapsis, se frena directo
  - src/Ors.Core/Physics/TransferAutopilot.cs:253-258: periapsis ya pasado = Aborted
  - src/Ors.Core/Physics/TransferAutopilot.cs:261-268: sin motor no hay frenado = Aborted
  - src/Ors.Core/Physics/TransferAutopilot.cs:273: la captura se verifica por orbita cerrada
  - src/Ors.Core/Physics/TransferAutopilot.cs:154-164: durante el costeo no se avanza mas de 200 s por fotograma
mutation:
  - 25 mutaciones en src/Ors.Core/Physics/TransferAutopilot.cs, una por rama: todas con rojo literal en su prueba
  - 3 mutaciones en ramas inalcanzables: corrida en verde, declaradas equivalentes con el motivo
risks:
  - La rama Aborted de VerifyCapture no se alcanza con el dominio actual: una quema de captura completa deja una orbita cerrada y una incompleta aborta en BurnAutopilot. Queda sin prueba propia.
  - No se midio el estado del arte antes de este ítem: la escena (SelfTest.Flight.cs, tecla G) no se volvio a correr.
`

## Inventario de ramas

- `TransferAutopilot.cs:61-73` — construcción: si `StartBurn` no puede armar la
  quema de salida (sin motor o sin combustible), la fase arranca en `Aborted`;
  si puede, en `WaitWindow`.
- `TransferAutopilot.cs:67` — plazo: `ventana + 3 x tiempo de transferencia +
  3600 s`. Es la única cota de "algo salió mal" durante el costeo.
- `TransferAutopilot.cs:96-99` — guarda de terminado: `Update` no hace nada si la
  fase es `Done` o `Aborted`.
- `TransferAutopilot.cs:103-106` — `WaitWindow` y `Departure` delegan en la quema
  y, al terminar, pasan a `Coast`.
- `TransferAutopilot.cs:108-120` — costeo: llegada si el cuerpo actual es el
  destino (`BeginCapture`), aborto si se venció el plazo.
- `TransferAutopilot.cs:122-124` — `Targeting`: al terminar la quema de
  periapsis, `BeginCircularization`.
- `TransferAutopilot.cs:126-128` — `Capture`: al terminar el frenado,
  `VerifyCapture`.
- `TransferAutopilot.cs:183-192` — sin quema terminada, la fase pública copia
  `Waiting`/`Aligned` solo cuando la fase es `WaitWindow` o `Departure`.
- `TransferAutopilot.cs:200-206` — llegada sin órbita válida: `Aborted`.
- `TransferAutopilot.cs:208-212` — llegada con órbita cerrada: `Done`.
- `TransferAutopilot.cs:214-231` — llegada abierta con periapsis bajo el umbral de
  captura: quema transversal y `Targeting`; sin combustible: `Aborted`.
- `TransferAutopilot.cs:233` — sin quema de periapsis: `BeginCircularization`.
- `TransferAutopilot.cs:239-251` — frenado sin órbita o con órbita cerrada.
- `TransferAutopilot.cs:253-268` — frenado sin plan (periapsis pasado) o sin
  motor: `Aborted`.
- `TransferAutopilot.cs:271-274` — verificación de captura por órbita cerrada.
- `TransferAutopilot.cs:139-165` — escalón de aceleración: tiempo real quemando,
  salto hasta la quema esperando, tope de 200 s por fotograma costeando.

## Tabla

| # | rama (archivo:línea) | prueba | mutación | rojo observado | veredicto |
|---|---|---|---|---|---|
| 1 | `TransferAutopilot.cs:72` | `TransferAutopilotTests.SinCombustible_AbortaAntesDeSalir` | `_burn is null ? Aborted: WaitWindow` → `WaitWindow` | `Expected: Aborted` / `Actual: WaitWindow` — `Con error: 1, Superado: 786, Total: 787` | **muerde** |
| 2 | `TransferAutopilot.cs:105` | `TransferAutopilotTests.LaQuemaDeSalida_PasaPorQuemaYTerminaCosteando` | `onDone:  => Phase = Coast` → `Phase = WaitWindow` | `Con error: 14, Superado: 773, Total: 787` (el estado no avanza) | **muerde** |
| 3 | `TransferAutopilot.cs:109` | `TransferAutopilotTests.LaCaptura_AlTerminarLaQuema_CierraLaOrbita` | `sim.CurrentBody == _target` → `!=` | `Con error: 11, Superado: 776, Total: 787` | **muerde** |
| 4 | `TransferAutopilot.cs:115` | `TransferAutopilotTests.SinLlegar_AlVencimientoDelPlazo_Aborta` | `sim.Time > _deadline` → `> _deadline + 10_000.0` | `Expected: Aborted` / `Actual: Coast` — `TransferAutopilotTests.cs:411` | **muerde** |
| 5 | `TransferAutopilot.cs:67` | `TransferAutopilotTests.SinLlegar_AlVencimientoDelPlazo_Aborta` | plazo `TransferTime * 3.0` → `* 1.0` | `Con error: 1, Superado: 786, Total: 787` | **muerde** |
| 6 | `TransferAutopilot.cs:123` | `TransferAutopilotTests.LaQuemaDePeriapsis_AlTerminar_PasaAFrenar` | `onDone:  => BeginCircularization(sim)` → cuerpo vacío | `Con error: 1, Superado: 786, Total: 787` (queda en `Targeting`) | **muerde** |
| 7 | `TransferAutopilot.cs:127` | `TransferAutopilotTests.LaCaptura_AlTerminarLaQuema_CierraLaOrbita` | `onDone:  => VerifyCapture(sim)` → cuerpo vacío | `Con error: 1, Superado: 786, Total: 787` (queda en `Capture`) | **muerde** |
| 8 | `TransferAutopilot.cs:186-189` | `TransferAutopilotTests.QuemandoElPeriapsis_ConservaLaFaseDeApunteria` | quitar el filtro `if (Phase is WaitWindow or Departure)` | `Con error: 3, Superado: 784, Total: 787` | **muerde** |
| 9 | `TransferAutopilot.cs:188` | `TransferAutopilotTests.QuemandoLaSalida_PideTiempoReal` | `: TransferPhase.Departure` → `: TransferPhase.WaitWindow` | `Con error: 2, Superado: 785, Total: 787` | **muerde** |
| 10 | `TransferAutopilot.cs:208-212` | `TransferAutopilotTests.Llegada_ConOrbitaCerrada_DeclaraLaLlegada` | `Phase = Done` → `Phase = Capture` | `TransferAutopilotTests.Llegada_ConOrbitaCerrada_DeclaraLaLlegada [FAIL]` — `Con error: 1, Superado: 786, Total: 787` | **muerde** |
| 11 | `TransferAutopilot.cs:214-217` | `TransferAutopilotTests.Llegada_ConPeriapsisBajo_SubeElPeriapsisAntesDeFrenar` | `_target.Radius + _captureAltitude` → `_target.Radius + 0.0` | `Con error: 3, Superado: 784, Total: 787` | **muerde** |
| 12 | `TransferAutopilot.cs:219` | `TransferAutopilotTests.Llegada_ConPeriapsisBajo_SubeElPeriapsisAntesDeFrenar` | `if (targeting is not null)` → `is null` | `Con error: 7, Superado: 780, Total: 787` | **muerde** |
| 13 | `TransferAutopilot.cs:233` | `TransferAutopilotTests.Llegada_ConPeriapsisAlto_FrenaEnElPeriapsis` | `BeginCircularization(sim)` → `Phase = Coast` | `Con error: 4, Superado: 783, Total: 787` | **muerde** |
| 14 | `TransferAutopilot.cs:253-258` | `TransferAutopilotTests.Llegada_ConPeriapsisYaPasado_Aborta` | `Phase = Aborted` → `Phase = Capture` | `TransferAutopilotTests.Llegada_ConPeriapsisYaPasado_Aborta [FAIL]` — `Con error: 1, Superado: 786, Total: 787` | **muerde** |
| 15 | `TransferAutopilot.cs:261-265` | `TransferAutopilotTests.Llegada_SinCombustible_AbortaAntesDeFrenar` | `Phase = Aborted` → `Phase = Capture` | `Con error: 1, Superado: 786, Total: 787` | **muerde** |
| 16 | `TransferAutopilot.cs:222-226` | `TransferAutopilotTests.Llegada_SinCombustibleConPeriapsisBajo_AbortaAntesDelApunteria` | `Phase = Aborted` → `Phase = Targeting` | `Con error: 1, Superado: 786, Total: 787` | **muerde** |
| 17 | `TransferAutopilot.cs:273` | `TransferAutopilotTests.LaCaptura_AlTerminarLaQuema_CierraLaOrbita` | `Done: Aborted` → `Aborted: Done` | `TransferAutopilotTests.LaCaptura_AlTerminarLaQuema_CierraLaOrbita [FAIL]` — `Con error: 1, Superado: 786, Total: 787` | **muerde** |
| 18 | `TransferAutopilot.cs:154` | `TransferAutopilotTests.Costeando_EligeLaAceleracionQueNoSaltaLaLlegada` | `maxCoastStep = 200.0` → `20_000.0` | `TransferAutopilotTests.Costeando_EligeLaAceleracionQueNoSaltaLaLlegada [FAIL]` — `Con error: 1, Superado: 786, Total: 787` | **muerde** |
| 19 | `TransferAutopilot.cs:158` | `TransferAutopilotTests.Costeando_EligeLaAceleracionQueNoSaltaLaLlegada` | `<= maxCoastStep` → `< maxCoastStep` | `TransferAutopilotTests.Costeando_EligeLaAceleracionQueNoSaltaLaLlegada [FAIL]` — `Con error: 1, Superado: 786, Total: 787` | **muerde** |
| 20 | `TransferAutopilot.cs:141-144` | `TransferAutopilotTests.QuemandoLaSalida_PideTiempoReal` | `if (WantsRealtime)` → `if (WantsRealtime && sim.Time < 0.0)` | `Con error: 1, Superado: 786, Total: 787` | **muerde** |
| 21 | `TransferAutopilot.cs:146` | `TransferAutopilotTests.EsperandoLaVentana_PublicaElInstanteDeLaQuema` | `if (WarpTargetTime is double target)` → condición siempre falsa | `Con error: 1, Superado: 786, Total: 787` | **muerde** |
| 22 | `TransferAutopilot.cs:79` | `TransferAutopilotTests.SinCombustible_AbortaAntesDeSalir` | `Phase is Done or Aborted` → `Phase is Done` | `Con error: 2, Superado: 785, Total: 787` | **muerde** |
| 23 | `TransferAutopilot.cs:82` | `TransferAutopilotTests.SinCombustible_AbortaAntesDeSalir` | `_burn?.WantsRealtime ?? false` → `?? true` | `TransferAutopilotTests.SinCombustible_AbortaAntesDeSalir [FAIL]` — `Con error: 1, Superado: 786, Total: 787` | **muerde** |
| 24 | `TransferAutopilot.cs:86` | `TransferAutopilotTests.EsperandoLaVentana_PublicaElInstanteDeLaQuema` | `{ Phase: BurnPhase.Waiting }` → `{ Phase: BurnPhase.Burn }` | `Con error: 2, Superado: 785, Total: 787` | **muerde** |
| 25 | `TransferAutopilot.cs:202-206` | `TransferAutopilotTests.Llegada_SinOrbitaValida_Aborta` | `Phase = Aborted` → `Phase = Done` | `TransferAutopilotTests.Llegada_SinOrbitaValida_Aborta [FAIL]` — `Con error: 1, Superado: 786, Total: 787` | **muerde** |

Cada fila se corrió con `dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj`
completo, compilando entre mutación y mutación, y se revirtió antes de la
siguiente. La tanda arrancó de `src/` con hash
`8a4e304443c18c279807059d3904d8c3232977910e7140f18003fa40a53921b8` y volvió a
ese mismo hash.

## Ramas equivalentes

Tres mutaciones dejaron la suite en verde y no son un hueco: la rama no se puede
alcanzar con el dominio actual. Se corrieron igual, y su corrida es
`Correctas! - Con error: 0, Superado: 787, Omitido: 0, Total: 787`.

- `TransferAutopilot.cs:96-99` — la guarda `if (IsFinished) return;` es
  inobservable: el `switch` de abajo no tiene brazo para `Done` ni para
  `Aborted`, así que el cuerpo que se salta no hace nada. Quitarla no cambia
  ninguna salida; queda como defensa contra un brazo futuro.
- `TransferAutopilot.cs:247-251` — `BeginCircularization` con órbita cerrada
  tampoco se alcanza: `BeginCapture` ya devolvió `Done` para una órbita cerrada,
  y el camino de `Targeting` deja una trayectoria abierta. La comprobación
  duplica la del llamador.
- `TransferAutopilot.cs:241-245` — la guarda de órbita nula de
  `BeginCircularization` es inalcanzable: sus dos llamadores
  (`TransferAutopilot.cs:233` y `TransferAutopilot.cs:123`) solo llegan con una
  órbita válida, porque `BeginCapture` la comprobó en `:202` y una quema no deja
  el estado sin cónica.

## Huecos que quedan

- `TransferAutopilot.cs:273` — la rama `Aborted` de `VerifyCapture` no se alcanza:
  una quema de captura completa deja la órbita cerrada, y una incompleta aborta
  antes por combustible en `BurnAutopilot.cs:118-123`. La mutación que se probó
  es la inversión del ternario, que sí muerde por la otra rama.

## Key Learnings

- Las fases que se encadenan (`WaitWindow` → `Departure` → `Coast` → `Targeting`
  → `Capture` → `Done`) solo se fijan si la prueba recorre la cadena completa: la
  mitad de las ramas del autopiloto son transiciones y no condiciones.
- `EnterSphereOfInfluence` y `RestoreState` son la palanca para probar llegadas
  sin volar cuarenta y cinco mil segundos: el costo de las 17 pruebas es 0,4 s.
- Una guarda duplicada en el llamador deja su copia inobservable; el inventario
  por línea lo detecta antes de escribir la prueba que nadie puede hacer fallar.
