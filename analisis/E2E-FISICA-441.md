# E2E física 441: el arrastre sin par y la banda térmica fija

Auditoría de los dos hallazgos del grupo B con los siete puntos de la
verificación de extremo a extremo (`COLA-UNIDADES.md:310-323`), la corrección
mínima aplicada y lo que queda declarado.

## Procedencia

- El encargo cita
  existe en este worktree**: la búsqueda literal solo encuentra las menciones de
  `TODO.md:563`, `:573` y `:574`, y la búsqueda por nombre no encuentra el archivo
  ni en el worktree ni en el repositorio principal.
  La auditoría se reconstruyó desde `TODO.md:574` y las coordenadas que trae.
- Divergencias de referencia: `analisis/AERO-TERMICA.md` fila 5 (punto de
  aplicación del arrastre) y fila 10 (superficie que absorbe).
- Medición del arrastre y del perfil de ascenso: `analisis/ARRASTRE-ASCENSO.md`.

---

## Punto 1 — El arrastre no genera par

`FlightSimulator.cs:541-547` aplica la fuerza del arrastre con
`_rigidBody.AddForce(drag.Force)`, es decir en el centro de masa. La referencia
aplica en `un punto desplazado hacia el centro de arrastre` con
`AddForceAtPosition` (fila 5 del informe).

### Los siete puntos

| # | Punto | Estado | Evidencia |
|---|---|---|---|
| 1 | Configuración y datos | **ausente** | No hay magnitud de centro de arrastre en el núcleo: `DragResult` solo lleva `Force` y `DynamicPressure` (`DragModel.cs:6-18`). |
| 2 | Lógica | **parcial** | La primitiva de fuerza descentrada existe (`RigidBody2D.cs:68-72`), pero el arrastre no la usa: `FlightSimulator.cs:546`. |
| 3 | Conexión con consumidores | **ausente** | `AddForceAtPosition` solo lo llama el empuje de los motores (`Vessel.cs:629`) y una prueba de diagnóstico (`PhysicsTests.cs:44`). |
| 4 | Acceso por controles o interfaz | no aplica | Es física pasiva: la alcanza la nave, no una tecla. |
| 5 | Efecto real en el juego | **ausente** | Ninguna escena mide par aerodinámico. `--mixed-test` mide el par de la aleta (`MIXEDTEST 4 … par=8,993 kNm`), que es otra fuente. |
| 6 | Persistencia y recuperación | no aplica | No hay estado que guardar: la fuerza se calcula por paso. |
| 7 | Prueba del recorrido completo | **ausente** | La divergencia está declarada (fila 5); no hay prueba que recorra nada porque la mecánica no existe. |

**Veredicto: sistema nuevo, no una constante.** El centro de arrastre necesita
una distribución de área por pieza, una magnitud pública nueva y par aplicado en
un punto; no hay forma de expresarlo como una línea sobre el código actual.
No se implementa: se declara con la cifra y la propuesta.

### Cifra del efecto

Medición fuera del repositorio (programa de consola contra `Ors.Core.dll`, sin
tocar el worktree) sobre la misma `PilaMinima` del banco
(`BalanceMarginTests.cs:378-403`), con el eje del aire de cola a morro y el
centro de arrastre propuesto como centroide de la silueta ponderado por la
franja lateral de cada pieza:

`text
MASA=9.970 t  INERCIA=20.380 t*m2  SECA=5.470 t
COM lateral=0.735 axial=-2.868 m
SILUETA franja=7.000 m  lateral=1.071 axial=-3.357 m
BRAZO CoD-CoM lateral=0.337 axial=-0.490 m  |r|=0.594 m
APLICACION a 0,2: brazo lateral=0.0673 axial=-0.0979 m  |r|=0.1188 m
ANGULO=   0  brazo_perp=0.0673 m  par=3.6838 kN*m  alfa=0.180752 rad/s2
ANGULO=   5  brazo_perp=0.0756 m  par=4.1365 kN*m  alfa=0.202967 rad/s2
ANGULO=  30  brazo_perp=0.1073 m  par=5.8680 kN*m  alfa=0.287928 rad/s2
`

- El brazo lateral de 0,337 m **no es de la referencia ni del jugador**: la
  `PilaMinima` del banco no espeja la cápsula de 2 m sobre el tanque de 1 m, así
  que el centroide de la silueta cae corrido. Una nave simétrica del editor
  (`AddPartMirrored`) tiene ese brazo en cero y solo le queda el axial de
  0,490 m: a 5° de ángulo de ataque da `0,2·0,490·sin 5° = 0,0085 m` y
  `α = 0,023 rad/s²`.
- Con la asimetría del banco, el par de 0° ya vale `3,7 kN·m` y `α = 0,18 rad/s²`.
  En 40 s de ascenso son 7,2 rad/s: confirma el comentario que hoy evita el
  modelo (`FlightSimulator.cs:543-545`, «casi imposible de volar sin control
  fino»).
- La aleta del `--mixed-test` da 8,99 kN·m de par: la autoridad existe, pero el
  arrastre se comería el 41 % de ella en el caso asimétrico.

### Propuesta (no implementada)

1. Agregar a `Vessel` un `DragCenter(Vec2d flowAxisLocal)`: centroide de las
   franjas laterales de las piezas unidas, ponderado por longitud, en
   coordenadas locales. Es el mismo recorrido que ya hace
   `ThermalModel.ExposedLength` (`ThermalModel.cs:166-184`); se puede compartir
   la proyección para no repetirla.
2. En `FlightSimulator.StepOnce`, cambiar `AddForce(drag.Force)` por
   `AddForceAtPosition(drag.Force, _rigidBody.LocalPointToWorld(lerp))` con
   `lerp = 0,2·(DragCenter − CenterOfMass)`, igual que la referencia.
3. Re-medir con eso el banco (`BalanceMarginTests`), `NewPartsCareerTests` y
   `--mixed-test`, y decidir antes si la aleta y el RCS alcanzan para
   contrarrestar el par; si no, el vuelo del jugador cambia de dificultad, y esa
   es una decisión de balance, no de esta unidad.

---

## Punto 2 — La banda fija de 0,5 m en el calor

`Vessel.ApplyHeating` marcaba como frontal toda pieza a menos de 0,5 m de la
punta (`Vessel.cs:400-412` antes de esta unidad, constante `exposureBand`). La
**silueta ya salía de la geometría** desde el ítem 403: `Vessel.FrontalArea` es
`0,5 · ThermalModel.ExposedLength` (`Vessel.cs:268-269`), la unión de las
siluetas proyectadas. La banda solo decidía **qué pieza se calienta**, y no
salía de la geometría: una pieza más ancha que la de adelante, tapada a medias,
quedaba fría, y una pieza cercana a la punta pero tapada se calentaba entera.

### Los siete puntos

| # | Punto | Estado | Evidencia |
|---|---|---|---|
| 1 | Configuración y datos | existía, con la banda como único umbral | `Width`/`Height` y `GridRect.Of` dan la geometría (`PartStructure.cs:10-20`); la banda era una constante local. |
| 2 | Lógica | existe | `Vessel.ApplyHeating` (`Vessel.cs:370-400`) + `ThermalModel.ExposureFractions` (`:212-284`). |
| 3 | Conexión con consumidores | existe | `FlightSimulator.StepOnce` llama a `ApplyHeating` (`FlightSimulator.cs:562-564`). |
| 4 | Acceso por controles o interfaz | no aplica | Física pasiva; el jugador la alcanza colocando un escudo o una pieza más ancha. |
| 5 | Efecto real en el juego | medido | Prueba nueva: 0 °C antes (rojo `ancho=0`) y 443,1 °C después; banco y `--mixed-test` sin cambio. |
| 6 | Persistencia y recuperación | existe | `part.Temperature` se guarda y se relee (`SaveGame.cs:69`, `:605`, `:948`). |
| 7 | Prueba del recorrido completo | parcial, declarado | La regla se prueba en `ThermalTests` (la nueva y `Calor_SoloAfectaALaCaraFrontal`); el tramo de escena térmica no tiene cifra propia: `--mixed-test` solo exige que no haya sobrecalentamiento (`SelfTest.Flight.cs:956-962`). |

**Veredicto: no era un sistema nuevo.** Reutiliza la proyección y la unión que
ya existían para la silueta; se corrige con `ExposureFractions` y tres ayudantes
privados en `ThermalModel`, y cinco líneas en `Vessel`.

### La corrección

- `ThermalModel.ExposureFractions` (`:212-284`): fracción de la franja lateral de
  la pieza que ninguna pieza unida más adelante en el eje del flujo tapa. Dos
  piezas lado a lado que llegan al mismo plano frontal no se tapan entre sí.
- `Vessel.ApplyHeating` (`:383-398`): el objetivo de cada pieza es
  `equilibrio · fracción`; la tapada entera sigue en cero y la parcial se
  calienta a la fracción del equilibrio.
- Aproximación declarada: sin polígonos por prefab, la pieza no puede partirse;
  una pieza cubierta a medias se calienta entera a esa fracción, no por franjas.
- La banda de 0,5 m desaparece: no se reemplaza por otra constante.

### Rojo, verde y cifras

`text
RED   dotnet test --filter "FullyQualifiedName~Calor_LaFranjaExpuesta"
      Mensaje de error: ancho=0
GREEN dotnet test --filter "FullyQualifiedName~Calor_LaFranjaExpuesta"
      Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1
`

La prueba nueva (`ThermalTests.cs:380-406`) arma un morro de 1 m de ancho
(`tank_1x2`) con un `tank_2x4` detrás: el ancho asoma 1 m de sus 2 m de franja,
así que su objetivo es la mitad del equilibrio y la cuenta
`0,02·(1+log10 3)·500·30 = 443 °C` cae dentro de la banda de la prueba. Con la
banda fija quedaba en 0 porque su cara frontal está 2 m atrás. Medido con el
mismo montaje fuera de la suite:

`text
CALOR: morro 1x2 con tanque 2x4 detras, aire 1000 C, 30 s
  franja_expuesta=2.000 m
  tank_1x2   fraccion=1.000 temperatura=886.3 C
  tank_2x4   fraccion=0.500 temperatura=443.1 C
`

El banco de balance no se movió: `BalanceMarginTests`, `NewPartsCareerTests`,
`ThermalTests`, `DifficultyHeatTests` y `PhysicsTests` en verde (55 casos), y la
suite completa en 893 superados. El paso de física con la nave de 30 piezas sigue
en el orden registrado (`PRUEBAS.md:202` registra 63,9 µs/paso), y la consulta de
exposición se calcula en una pasada por paso —ordena las piezas por plano frontal
y mantiene la unión de franjas tapadas—, no una vez por pieza:

`text
PERFTEST fisica29=61,3 us/paso simple_descenso=25,4 us/paso piezas=30/30 valida=True pasos=1000/1000
PERFTEST veredicto digest=ok presupuesto=ok perfil=no
`

---

## Lo que no se hizo

- **Centro de arrastre real (punto 1):** es un sistema, no una línea. Queda
  declarado arriba con su cifra y su propuesta; la auditoría de ese punto es
  **parcial**.
- **Tramo de escena del calor:** no hay escena que mida la temperatura de una
  pieza tapada; se declara en el punto 7.

## Fragmento de documentación

`analisis/cambios/e2e-fisica-441.md` corrige la fila 10 de
`analisis/AERO-TERMICA.md`, que todavía describe la banda fija. Verificado
con `pwsh tools/aplicar-cambios.ps1 -Simular`: el bloque da
`[aplica] analisis/AERO-TERMICA.md`.

## Key Learnings

- **La banda de 0,5 m no era la silueta: era la clasificación de qué pieza se
  calienta.** La silueta ya salía de la geometría desde el ítem 403; el defecto
  estaba en decidir exposición por cercanía a la punta, y se corrige restando a
  cada franja la franja de las piezas que tiene adelante.
- **El arrastre sin par no es un detalle cosmético.** Con la asimetría del banco
  el par llega a 3,7 kN·m y `α = 0,18 rad/s²`; con una nave simétrica y 5° de
  ángulo de ataque, `α = 0,023 rad/s²`. La aleta del `--mixed-test` da 8,99 kN·m,
  así que la autoridad existe pero el margen se come.
- **Una corrección de calor no mueve el balance del ascenso.** El banco y
  `--mixed-test` quedaron idénticos con el calor geométrico: el acoplamiento que
  importa es el del arrastre, no el térmico.
