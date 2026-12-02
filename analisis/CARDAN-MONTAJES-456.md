# Cardán en cualquier montaje (456)

El 452 corrigió el signo del cardán con una prueba y un montaje: el motor debajo
del centro de masa. Esta unidad comprueba la regla general que dejó escrita
`src/Ors.Core/Parts/Vessel.cs:617`:

`csharp
double lever = System.Math.Sign(CenterOfMass.Y - part.LocalCenter.Y);
`

El par del cardán tiene que sumar en el sentido del mando en cualquier montaje,
y un motor a la altura del centro de masa no tiene que desviar ni romper la
cuenta.

La medición no sale de las pruebas del escritor: es un programa de consola
compilado contra `src/Ors.Core/bin/Debug/net8.0/Ors.Core.dll` en un directorio
temporal (con `HOME` y `TMPDIR` adentro), que arma cada nave con
`PartCatalog.Require` y mide `RigidBody2D.AccumulatedTorque` después de
`Vessel.ApplyThrust`. Las pruebas nuevas repiten las tres reglas dentro de la
suite.

## Montajes y cifras

| # | Montaje | Brazo (m) | Ángulo con mando +1 | Par del cardán +1 / −1 (kN·m) | Esperado (kN·m) | Veredicto |
|---|---|---|---|---|---|---|
| A | Hawk debajo del centro de masa (nave de una etapa del 452) | −3,054545455 | +0,06981317 | +250,575400085 / −250,575400085 | 250,575 | **cumple** |
| B | Hawk encima del centro de masa (caso espejo) | +3,054545455 | −0,06981317 | +250,575400085 / −250,575400085 | 250,575 | **cumple** |
| C | Hawk a la altura del centro de masa (brazo nulo) | 0 | 0 | 0 / 0 | 0 | **cumple** |
| E | Dos Hawk en línea, uno arriba y otro abajo | −2,126760563 y +7,873239437 | −0,06981317 y +0,06981317 | 174,465853262 / −174,465853262 y 645,870277969 / −645,870277969 | 174,466 y 645,870 | **cumple** |

En A y B el par del mando (`ControlTorqueRules.Torque` con eje +1) es
+79,313636364 kN·m: el cardán suma +250,575 en el mismo sentido y lo multiplica
por 3,16. El signo del ángulo cambia entre A y B (el brazo cambió de signo) y el
del par no, que es la regla del 452.

La suma de E con los dos motores encendidos y mando +1 es +820,336131231 kN·m, y
con mando −1 es −820,336131231 kN·m: exactamente la suma de los dos aportes y
simétrica. Los dos Hawks están sobre el eje del centro de masa, así que el término
lateral `r_x · F · cos(δ)` es nulo y la cifra esperada es sólo
`empuje · |brazo| · sen(rango)`.

### Control extra: motor radial, brazos distintos y descentrado

Un Kolibri radial en (2,2) sobre la nave de una etapa descentra el centro de masa y deja
brazos de 3,026785714 m (Hawk) y 1,526785714 m (Kolibri). Medido con un solo motor
encendido por vez y mando +1, los aportes son +248,374900709 y +18,736931318; con
mando −1, −248,221435875 y −20,385102707. Los dos van en el sentido del mando. La
diferencia con `empuje · brazo · sen(rango)` (248,295 y 19,563) es el término
`r_x · F · (cos δ − 1)` del motor descentrado, 0,08 y 0,83 kN·m, no un error de
signo.

## Los cuatro casos del encargo

1. **Motor por encima del centro de masa**: cumple. Par +250,575400085 kN·m con
   mando +1 y −250,575400085 con mando −1; fuerza lateral −82,033613123 kN, que
   es la reacción del lado opuesto a la tobera.
2. **Brazo nulo**: cumple. Centro de masa (1; 1) y centro del motor (1; 1):
   ángulo 0, par 0, fuerza (0; 1176) kN, `MathUtil.IsFinite` verdadero. La regla
   está declarada en `src/Ors.Core/Parts/Vessel.cs:562-564` («no tiene brazo con
   el que girar y no desvía») y `System.Math.Sign(0)` da 0, no una división.
3. **Dos motores con brazos distintos**: cumple. Cada motor aporta
   `empuje · |brazo| · sen(rango)` con el signo del mando; la suma es la de los
   dos aportes, en los dos sentidos.
4. **Cardán apagado y motor desprendido**: cumple en los montajes nuevos. En B,
   apagado, el par total es 0 y el ángulo 0. En E, con el Hawk de arriba
   desprendido, queda 645,870277969, el aporte del de abajo. En el montaje radial,
   apagado, quedan 185,0625 kN·m que son el par de la pieza descentrada: los
   ángulos de los dos motores son 0.

## Los siete puntos E2E

| # | Punto | Veredicto | Evidencia |
|---|---|---|---|
| 1 | Configuración y datos | cumple | `PartInstance.GimbalOn` (por pieza, por defecto `true`, `PartInstance.cs:108`) y `PartDefinition.GimbalRange`; el brazo no es un dato guardado, sale de `CenterOfMass`. Esta unidad no agrega datos. |
| 2 | Lógica | cumple | `Vessel.cs:615-622`; cuatro pruebas en `GimbalToggleTests`: la del 452 y las tres nuevas. |
| 3 | Conexión con consumidores | cumple | `FlightSimulator.cs:491` llama `ApplyThrust(_rigidBody, Throttle, TurnAxis)` en cada paso, fuera de las pruebas. |
| 4 | Acceso por controles o interfaz | cumple | `KeyBindings.cs:137` mapea `KeyAction.Gimbal` a `Q`, `Main.cs:882` despacha la tecla y `Main.cs:2831` consulta el mapa; `--mixed-test` aprieta Q contra la misma tabla. |
| 5 | Efecto real en el juego | cumple, con alcance declarado | `MIXEDTEST 18`: giro 0,517735 contra 0,360000 rad/s. La escena usa `DemoRocket`, con los motores debajo del centro de masa: **el caso espejo no lo mide ninguna escena**; lo fija la prueba del núcleo. |
| 6 | Persistencia y recuperación | cumple | `MIXEDTEST 18` guarda con el cardán apagado y relee: `guardado=True releidos_apagados=2`; `MIXEDTEST 18a` mide `releido_giro=0,360000`. |
| 7 | Prueba del recorrido completo | no cubierto entero | `MIXEDTEST 18` recorre tecla → regla → guardado → recarga → efecto para un montaje. El recorrido equivalente guardando una nave con el motor arriba no existe. Se declara. |

## Defectos y declaraciones

- **Sin bloqueantes.** No se encontró ningún montaje donde el cardán reste par.
- **Advertencia (no del 452):** un eje de giro `NaN` se propaga a la fuerza y al
  par. `MathUtil.Clamp` no sanea `NaN` (`MathUtil.cs:15-16`) y `ApplyThrust` no
  filtra el eje (`Vessel.cs:617-621`); medido: con `turnAxis = NaN` el par de E
  sale `NaN`, mientras que `ControlTorqueRules.Torque` ya devuelve 0 para un eje
  no finito (`ControlTorqueRules.cs:129-134`) y `ApplyReactionControl` tampoco
  lo filtra (`Vessel.cs:675`). El eje llega del teclado, no de un archivo, así
  que no es un caso realista hoy; **unidad propuesta**: descartar ejes no finitos
  en `ApplyThrust`, `ApplyReactionControl` y `ApplyReactionTranslation` con la
  misma guarda que `ControlTorqueRules`.
- Un eje fuera de rango sí se recorta: con `turnAxis = 2` el par de E es
  820,336131231, igual que con +1.

## Pruebas agregadas

Se sumaron tres a `tests/Ors.Core.Tests/GimbalToggleTests.cs` porque ninguno de
los tres casos estaba fijado (el 452 sólo fijó el motor debajo del centro de
masa):

- `ConElMotorPorEncimaDelCentroDeMasa_ElCardanSumaParEnElSentidoDelMando`: el
  caso espejo, con los dos sentidos del mando.
- `ConElMotorALaAlturaDelCentroDeMasa_ElCardanNoAportaParNiRompeLaCuenta`: brazo
  nulo, con la precondición de que el centro del motor cae sobre el centro de masa.
- `ConDosMotoresDeBrazosDistintos_CadaUnoSumaParEnElSentidoDelMando`: dos motores
  aislados uno por vez, la suma con los dos encendidos y los dos sentidos.

Total de la suite: **952 → 955**.

Mutación de control sobre una copia del worktree (sin `.git`), con el signo
anterior al 452 (`double lever = 1.0;`): las tres pruebas nuevas fallan y las seis
anteriores pasan.

## Evidencia

`text
dotnet build Ors.slnx -v q --nologo
    1 Advertencia(s)
    0 Errores

dotnet test --no-build --filter "FullyQualifiedName~GimbalToggleTests"
Correctas! - Con error:     0, Superado:     9, Omitido:     0, Total:     9, Duración: 39 ms - Ors.Core.Tests.dll (net8.0)

dotnet test --no-build
Correctas! - Con error:     0, Superado:   955, Omitido:     0, Total:   955, Duración: 3 s - Ors.Core.Tests.dll (net8.0)

Godot --headless --path game --quit-after 200000 -- --mixed-test
MIXEDTEST 18 cardan tecla=True apagado=True motores=2 aviso="Cardan apagado en 2 motor(es)." otra_tecla=True giro=0,517735/0,360000 rad/s angulo=0,0698/0,0000 guardado=True releidos_apagados=2 ok=True
MIXEDTEST 18a cardan sin_motor=True/0 aviso="La nave no tiene motores con cardan." releido_giro=0,360000 ok=True
MIXEDTEST OK

mutation: double lever = 1.0;  (copia temporal, sin.git)
Con error Ors.Core.Tests.GimbalToggleTests.ConElMotorPorEncimaDelCentroDeMasa_ElCardanSumaParEnElSentidoDelMando
Expected: 250,58000000000001 (rounded from 250,57540008507908)
Actual:   -250,58000000000001 (rounded from -250,57540008507939)
Con error Ors.Core.Tests.GimbalToggleTests.ConElMotorALaAlturaDelCentroDeMasa_ElCardanNoAportaParNiRompeLaCuenta
Expected: 0 (rounded from 0)
Actual:   0,06981317008 (rounded from 0,069813170079773182)
Con error Ors.Core.Tests.GimbalToggleTests.ConDosMotoresDeBrazosDistintos_CadaUnoSumaParEnElSentidoDelMando
Expected: 174,47 (rounded from 174,46585326178587)
Actual:   -174,47 (rounded from -174,46585326178612)
Con error! - Con error:     3, Superado:     6, Omitido:     0, Total:     9, Duración: 62 ms - Ors.Core.Tests.dll (net8.0)

probe (Ors.Core.dll, directorio temporal)
A_giro+1_par=250.575400085  A_giro-1_par=-250.575400085  A_par_mando_+1=79.313636364
B_giro+1_par=250.575400085  B_giro+1_angulo=-0.06981317  B_giro+1_fuerza_x=-82.033613123
C_giro+1_par=0  C_giro+1_angulo=0  C_brazo=0  C_finito=1
total_giro+1=820.336131231  total_giro-1=-820.336131231
solo y=1: +1=645.870277969 ang=0.06981317 -1=-645.870277969 base0=0 esperado=645.870277969
solo y=11: +1=174.465853262 ang=-0.06981317 -1=-174.465853262 base0=-0 esperado=174.465853262
desprendido_arriba_giro+1=645.870277969
apagado_total_giro+1=0
`

Las cinco últimas cifras son del montaje E (centro de masa en 8,873239437 m): el
par de cada motor medido con el otro apagado coincide con el esperado hasta el
último dígito, y con el de arriba desprendido queda sólo el del de abajo.