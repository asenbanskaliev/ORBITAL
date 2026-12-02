# 452 — El cardán suma par en el sentido del mando

Fragmentos pendientes para que el padre aplique en una sola pasada.

`text
archivo: game/Scripts/SelfTest.Flight.cs
donde: comentario de la sección 18 de `--mixed-test` (líneas 2173-2177), antes de `bool gimbalKeyOk`
antes: // El observable es la diferencia, no un sentido: con el eje de giro
        // pedido, el cardan cambia el giro medido de la nave (0,202 contra 0,360
        // rad/s en la corrida del 30/11/2026) y la pieza vectoriza solo cuando
        // esta encendido. El sentido medido queda anotado en el aviso de la
        // linea, no como regla: la fisica del cardan no se toca en esta unidad.
despues: // El observable es la diferencia, y ahora tambien el sentido: con el eje
        // de giro pedido el giro medido de la nave es mayor con el cardan
        // encendido que apagado (0,517735 contra 0,360000 rad/s en la corrida del
        // 30/11/2026), porque el desvio suma par en el sentido del mando en vez
        // de restarlo (unidad 452). La pieza vectoriza solo cuando esta
        // encendido.
comando: Godot --headless --path game --quit-after 200000 -- --mixed-test
`

`text
archivo: PRUEBAS.md
donde: línea 23 y fila «Casos y suites» de la tabla (las dos que la unidad 448 deja en 922 casos en 115 suites)
antes: Total: 922 casos en 115 suites
despues: Total: 950 casos en 118 suites
comando: dotnet test --list-tests   (corrida de este árbol: 950 casos y 118 suites; esta unidad suma 1 caso y ninguna suite, de 949 a 950)
`

`text
archivo: PRUEBAS.md
donde: fila `GimbalToggleTests` de la tabla de suites (la introduce el fragmento de la unidad 440 con 5 casos)
antes: | `GimbalToggleTests` | 5 | Interruptor de la vectorizacion: sin motor con cardan no toca nada, el primer toque apaga todos los motores ligados, el segundo los enciende, un estado mezclado converge al encendido en un solo toque, un motor desprendido no cuenta, y con el cardan apagado el motor no vectoriza ni inclina el empuje (la fuerza lateral del motor inclinado desaparece y el angulo vuelve a cero). |
despues: | `GimbalToggleTests` | 6 | Interruptor de la vectorizacion: sin motor con cardan no toca nada, el primer toque apaga todos los motores ligados, el segundo los enciende, un estado mezclado converge al encendido en un solo toque, un motor desprendido no cuenta, con el cardan apagado el motor no vectoriza ni inclina el empuje, y con el eje de giro pedido el cardan suma par en el mismo sentido que el mando (120 t · 9,8 · brazo · sen 4° = 250,58 kN·m sobre el Hawk, no el mismo numero con el signo cambiado). |
comando: dotnet test --filter "FullyQualifiedName~GimbalToggleTests"
`

## El signo: por qué suma y no resta

En la referencia no alcanza para decidirlo.
sólo dice que la referencia puede apagar la vectorización por motor, y
cuya la curva `X` recorre la tobera entre −3…3: no hay eje, escala ni sentido que
diga hacia dónde gira para un eje de giro positivo.
menciona el cardán. La decisión es física y se declara así.

La física mínima: el desvío tiene que aportar par en el mismo sentido que el
mando, porque el mando pide un giro y el motor es el actuador de ese giro. Con
el empuje nominal en +Y local y el motor debajo del centro de masa, el par que
agrega un ángulo `δ` de tobera es `F · r_y · δ` con `r_y < 0`. Para que salga
positivo con `turnAxis > 0`, `δ` tiene que tener el signo del brazo. El código
anterior usaba `δ = turnAxis · rango` fijo, que es el signo correcto sólo si el
motor está arriba del centro de masa: medido en la nave de fábrica restaba
0,158 rad/s de los 0,360 del mando (`giro=0,202265/0,360000`).

Cambio: el ángulo de la tobera lleva el signo del brazo (`Sign(CoM.Y −
part.LocalCenter.Y)`) y la fuerza de reacción se aplica al lado contrario del
ángulo, que es lo que hace una tobera inclinada. Con el motor arriba del centro
de masa el desvío se invierte y el par también suma; con el motor a la altura
del centro de masa no hay brazo y no se desvía.

El banco de balance no se mueve: el empuje conserva módulo y componente
vertical, así que `BalanceMarginTests` sigue midiendo 9 449 m de margen y
5 069 m/s de delta-v en la nave de la partida rápida.
