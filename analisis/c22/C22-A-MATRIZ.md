# C22-A — Matriz de misiones y evidencia ejecutable

**Estado técnico: 36 puntos de comprobación inventariados.** Esta matriz sustituye la foto de preparación que decía «0 completos». Distingue aserciones ejecutadas de aceptación: no son 36 campañas independientes, no se han ejecutado todas las combinaciones ni se ha firmado C22. La matriz histórica C22-B, la revisión C22-R y el caso histórico de doble cobro quedan como antecedentes, no como resultados actuales.

## Qué significa cada estado

- **Completo**: hay evidencia del criterio funcional de la fila, en el camino y alcance indicados. No certifica el escritorio físico, replay audiovisual ni un escenario más amplio.
- **Parcial**: hay evidencia relevante, pero falta una variante o una decisión para el alcance literal.
- **No conforme al guion**: una ejecución completa contradice el criterio escrito, sin decidir si corregir código o especificación.
- **Sin medir**: no hay una ejecución pertinente. No se usa «no aplica» para tapar carencias.

El paquete C22 exige escena inicial, configuración, seed, entradas, reloj, checkpoints, estados esperados, criterio de éxito y timeout, más secuencia o replay y registros. Aquí se conserva ese contrato. Los grupos comparten **Windows, Godot Mono 4.7.2 y SDK 11.0.100**; perfiles temporales explícitos por grupo (sólo se comparten entre fases que requieren reapertura), entrada de teclado/ratón por el despacho del juego, `--fixed-fps 60` y límites explícitos por transición y proceso. **Headless no equivale a teclado físico ni captura de escritorio.**

## Registro de ejecuciones

| Clave | SHA y prueba Windows | Repetición / reloj / límites |
| --- | --- | --- |
| B | [#32 / C22 base][B], `dfc9eff45b881d1022117f45f88ee0c3c4e02949` | `ci-c22-editor-launch.yml`: 90 s por proceso general, 180 s para 10 km→órbita→deórbita→amerizaje. Editor inicial Normal, simetría apagada por X; semilla **0 observada** en el Main del diseño inicial. Otros escenarios usan los perfiles y configuración del arnés; no se atribuye por inferencia una seed observada a todas las filas. |
| E | [#32 / BuildTutorial][E], mismo SHA | `ci-c22-build-tutorial.yml`, dos procesos Menu y perfil común para F5/Continuar, 90 s por fase. |
| V | [#32 / FlightTutorial][V], mismo SHA | `ci-c22-flight-tutorial.yml`, dos procesos Menu y perfil común para F5/Continuar, 90 s por fase. |
| X | [#32 / N7][X], mismo SHA | `ci-c22-crash-challenge.yml`, dos perfiles y procesos de editor independientes, 90 s por caso. |
| O | [#32 / N10][O], mismo SHA | `ci-c22-challenge-order.yml`, hasta 150 s por fase; comienza en Editor, guarda y continúa desde nuevo Menu. |
| R | [#38 / contactos emparejados][R], `364d35b28a68df6b7b2b5385ddb099d3188e3ce1` | `ci-c22-n9-hard-contact.yml`, hasta 180 s por fase. Órbita de juego guardada con F5, tres copias byte a byte de ese perfil; cada nueva carrera de vuelo sigue Menu→Construir→Enter. [Registros][Rlog]. |
| N | [#39 / N1][N], `c7382fecd667e53fc2e6820a7fc5513f8801f1a7` | `ci-c22-n1-evidence.yml` llama sólo al tramo inicial de B; 90 s, mismo Editor y semilla de la ruta base. |
| Q | [#40 / segundo despegue cualificado][Q], `4e8407ef72da367ef42479772dcd967089becd91` | `ci-c22-n5-qualified.yml`: reutiliza la ruta Editor→Main; dos contactos sin F5/F9, sin reposicionar ni cambiar de nave, dentro de un proceso limitado a 90 s. |
| F | [#41 / variante frágil][F], `fd491538ecebd7f23c394b2be22fefcdf68f153e` | `ci-c22-n9-fragility.yml`: dos perfiles gemelos de órbita previa, compra F7 y montaje diferencial en editor; 180 s por fase. |
| D | [#44 / regreso orbital continuo y seco][D], `2ad1463a3ef37135139d5abf00be4cc8f520112d` | `ci-c22-dry-return-candidate.yml`: un solo intento de máximo 300 s, Earth Normal semilla 0, desde Editor y sin reiniciar/cargar; conserva [registro del corredor][Dlog]. |

B/E/V/X/O se ejecutaron sobre el mismo SHA, que es ancestro de R, N, Q, F y D. R **no** volvió a ejecutar todas las familias. N ejecutó sólo el recorrido inicial de #39; D es otra comprobación dirigida, no la puerta integral. Los workflows y autotests indicados contienen las secuencias de eventos y aserciones, y conservan stdout/stderr, telemetría y códigos. Los diseños y precondiciones se precisan donde determinan el oráculo; no se rellenan las semillas no impresas, una duración humana o capturas inexistentes.

## Matriz por caso

| Caso | Escena y transición | Éxito / marcador verificable | Estado |
| --- | --- | --- | --- |
| Pantalla 1 | Menu: Continuar sin partida y Construir | B `MENU C0 OK`: aviso real con margen de 16 px, cambio a Editor y sin escritura. | Completo |
| Pantalla 2 | Editor: clic en la paleta de cápsula, tanque, motor y paracaídas | B/N `C22BUILDTST INPUT`: antes de cada clic en cuadrícula, el arnés exige ID seleccionado y recuento de piezas idéntico tras el clic de paleta. | Completo |
| Pantalla 3 | Editor: colocar cuatro piezas unidas; Enter | B/N `NEGATIVE/DESIGN/FLIGHT OK`: sin mando rechaza, al añadir las cuatro piezas exactas guarda el plano y entra en Main. | Completo |
| Pantalla 4 | Main, nave apoyada: Enter | B/N `LAUNCH/REVERT OK`: motor encendido, física y foto nueva que F4 restaura con posición/combustible. | Completo |
| Pantalla 5 | Main: W/S y A/D, pulsar y soltar | B/N `AXES / CONTROLS OK`: aceleración y giro llegan al simulador y dejan de cambiar al soltar. | Completo |
| Pantalla 6 | Main: superar 1.000 m | B/N `THRESHOLD`: 1.000,859 m, misión armada, 1.200 créditos, cero misiones pagadas y misma huella de perfil. | Completo |
| Pantalla 7 | Main: primer contacto seco y F durante descenso | B/N `PAD CHUTE REFUSED / PARACHUTE / CONTACT OK`: no se abre en plataforma; se abre en el descenso y toca tierra (`Landed`). | Completo |
| Pantalla 8 | Main: contacto remunerado sin F5 | B/N `REWARD / REWARD HUD OK`: +198, una misión, fondos 1.398, aviso correcto presente a 4,8 s y ausente a 5,2 s del reloj de prueba. | Completo |
| Pantalla 9 | Main: F5; nuevo proceso Menu→Continuar | B `SAVE OK / REOPEN OK mode=save`: partida/desafíos, aviso de guardado con ruta (prefijo congruente si se abrevia) y reapertura con el mismo paso. | Completo |
| Pantalla 10 | Main: Esc → botón Menú principal | B `C22HOPTST PAUSE MENU OK`: abre pausa real, pulsa botón y comprueba la escena Menu. | Completo |
| `challenge_10km` | Editor→Main: compra y monta Hawk/tanque alineados; ascenso real | B/O `FIRST / COMPLETE OK`: 5.000,353→10.001,606 m (O), pasos en orden, sin premio ni escritura del desafío durante vuelo. | Completo |
| `challenge_orbit` | Main: tras 10 km, piloto real P | B/O `HEIGHT / COMPLETE OK`: 40.001,887 m y periapsis 30.103,556 m sobre mínimo 30.000 m (O); no paga. | Completo |
| `challenge_return` | Editor→Main: ganar 10 km y órbita; mantener la misma nave hasta contacto seco | D: órbita cerrada con periapsis 30.465,919 m, arco 2.010,024 m, 171/171 muestras secas del corredor, deórbita y entrada atmosférica, F, `Landed` en Earth a 3,022 m/s. Cuatro pasos, cinco piezas y sólo +198 ordinarios. R conserva el control suborbital independiente (3,153 m/s); B conserva el control de agua. | Completo |
| `BuildTutorial` | Menu→Editor: mando → tanque → motor → paracaídas → válido | E: pieza desconectada no permite el último paso; se corrige con clic real; `EDITOR COMPLETE / SAVE / REOPEN OK` después de F5 y Continuar en otro proceso. | Completo |
| `FlightTutorial` | Menu→Editor→Main: despegue → ascenso → separación → regreso | V: 1,037 m de salida real (no caída del spawn), 1.001,777 m, Space separa Hawk, F y contacto a 7,561 m/s. `SAVE / REOPEN OK` en proceso nuevo, sin reabrir guía terminada. | Completo |
| N1 | Editor con motor/tanque conectados pero sin mando: Enter | B demuestra evento y rechazo sin escrituras; N exige que el motivo de mando ausente aparezca en la barra real: `NO COMMAND OK`. | Completo |
| N2 | Editor: desconexión y luego piezas puestas sobre la misma celda: Enter | B `DISCONNECTED / OVERLAP OK`: en los dos casos el montaje inválido existe, se recibe Enter, se lee el motivo, no hay vuelo/escritura. No es una mera prevención al colocar. | Completo |
| N3 | Menu→Editor con plano válido en disco pero motor Hawk no adquirido | B `LOCKED OK`: fixture de otro perfil; el lector normal abre el plano, Enter se recibe, nombre de pieza bloqueada y rechazo sin escritura. | Completo |
| N4 | Main: despegue real y toma por debajo de 1.000 m | B `SHORT LANDING OK`: pico 209,321 m, impacto 10,972 m/s, sin cobro, misión ni aviso. | Completo |
| N5 | Main: dos despegues/contactos en la misma nave sin recarga ni reinicio | B: segundo salto de 27,595 m no paga. Q: dos picos de 1.698,448/1.536,052 m y dos contactos secos a 3,322/3,350 m/s; ambos pagan +198 y +1 (disco 833/1 → 1.031/2, primer pago en respaldo). Se arma otra misión al superar el umbral y se borra la marca anterior. **Conflicto entre guion y regla de economía; no es la repetición de un aterrizaje por F9**. | No conforme al guion |
| N6 | Main: contacto inicial, sin mando de despegue | B `INITIAL CONTACT OK`: se observa la plataforma sin pago, cambios en saldo o misión, ni aviso. | Completo |
| N7 | Main: choque con 10 km activo; repetir con 10 km ya completado | X `OUTCOME OK`: impactos 89,957/407,569 m/s; fracasa el activo, se conserva el completado anterior y no hay cobro. | Completo |
| N8 | Main: trayectoria orbital→deórbita→entrada→amerizaje | B `ARC / DEORBIT / ENTRY / SPLASH OK`: 2,556 m/s en agua tras arco, +198 ordinarios, sin pasos terrestres. | Completo |
| N9 | Main: contactos en seco después del despegue y arco de Regreso | R: 7,730 m/s, 3 pasos y suave pendiente; sin paracaídas 174,297 m/s destruye. F: nominal (umbral catastrófico 22) sobrevive a 11,059; dos RCS pasivos (umbral 10) destruyen a 10,986 m/s, pasos 2 y sin pago. **Fragilidad mecánica acreditada**; el catálogo no permite cambiar sólo el material del casco. | Parcial |
| N10 | Menu→Partida rápida con órbita previa guardada y Regreso pendiente | O `BLOCKED OK`: contacto seco 2,748 m/s verifica predicados tardíos, pero primer paso sigue pendiente y progreso 0. | Completo |
| N11 | Menu→Main: archivo con versión no soportada y caso con salto, más control válido | B `INVALIDTST START OK`: rechazo por ambos motivos, progreso vacío, aviso HUD; control válido no muestra aviso y conserva pasos. | Completo |
| N12 | Main: F5 en aire, primer cobro, F9 y contacto; repetir por Menu→Continuar | B `AIR SAVE / REPLAY OK`: 1.366,465 m, contacto repetido 10,529 m/s, saldo 1.398 y una misión tanto en F9 como en proceso nuevo. **Formato moderno**; v5 histórico sin foto queda en decisión aparte, no se acredita. | Parcial |
| N13 | Main: cobro, 5 km y salida sin F5; nuevo Menu | B `OMIT CLOSE / REOPEN OK mode=omit`: no hay partida que Continuar; Partida rápida recupera saldo/misión, no el paso. | Completo |
| C0 | Menu: camino Continuar sin partida→Construir | B `MENU C0 OK`: comparar huellas antes/después en perfil vacío y con plano de prueba; sin escrituras. | Completo |
| C1 | Editor: Enter con cuatro piezas conectadas | B/N `DESIGN / FLIGHT OK`: las cuatro piezas exactas quedan en `diseno.json` al entrar en vuelo. | Completo |
| C2 | Main: cruce real de 1.000 m con perfil aislado | B/N `THRESHOLD / ALTITUDE OK`: 1.000,859 m, carrera intacta y archivos sin cambio por el umbral. | Completo |
| C3 | Main: contacto tras armar misión, antes de F5 | B/N `REWARD`: `carrera.json` ya contiene +198 y +1 misión, sin partida/desafío todavía en la ruta inicial. | Completo |
| C4 | Main: 5 km y comparación de huellas antes de F5 | B `MEMORY OK`: 5.001,141 m, paso en memoria, sin `desafios.json` ni partida. | Completo |
| C5 | Main: F5 después de 5 km → Menu/Continuar | B `SAVE OK / SAVE CLOSE / REOPEN OK`: persiste partida y desafío, reabre mismo paso. | Completo |
| C6 | Menu→Editor: F7, oferta y compra de mejora RCS | B `BUY / REOPEN OK`: costo 250, quedan 1.148 y una misión; compara carrera/mejoras/desafío y confirma que progreso de disco previo se conserva al volver. | Completo |
| C7 | Main: cerrar con paso alcanzado y sin F5 → Menu | B `OMIT CLOSE / REOPEN OK`: paso perdido, 1.398 y una misión se conservan. | Completo |

## Balance y reservas

**33 completos funcionales, 2 parciales en su alcance literal (N9/N12), 1 no conforme al guion (N5), 0 sin medir**; el conteo enumera las 36 filas de arriba, no equivale a 36 sesiones distintas ni a aceptación integral. P1–P9 del guion se cruzan con las pantallas/checkpoints; no se cuentan aparte.

1. **Regreso orbital continuo y seco ≤5 m/s:** acreditado en el SHA de D, no por composición de pruebas anteriores. [#30][orbital] permanece como evidencia histórica de trayectorias húmedas; la aceptación integral del paquete sigue separada.
2. **N5/N9/N12:** decidir la regla de una segunda misión cualificada, si la fragilidad por componentes cubre la expresión «casco frágil», y qué hacer con partidas históricas v5 sin foto. No cerrar por inferencia. El dossier [Decisiones y validación](../ORBITAL-DECISIONES-Y-VALIDACION.md) reúne alternativas y reservas.
3. **Aceptación C22:** faltan las verificaciones humanas, grabación/telemetría y semilla cuando el escenario requiera probarlas, y la validación independiente formal del paquete (incluidas mutaciones/controles desechables o equivalentes). No se atribuye un PASS integral ni se amplía por inferencia la puerta de C23/FPS/hardware.
4. La [sonda de N12 histórica](C22-N12-REPRODUCCION.md) y la [revisión previa](C22-R-REVISION.md) siguen siendo antecedentes; el caso moderno acreditado arriba usa las entradas reales del juego, no una llamada a `ApplySaveKey` desde el arnés histórico.

[B]: https://github.com/asenbanskaliev/ORBITAL/actions/runs/47006628379/job/143913381847
[E]: https://github.com/asenbanskaliev/ORBITAL/actions/runs/47006628379/job/143913382173
[V]: https://github.com/asenbanskaliev/ORBITAL/actions/runs/47006628379/job/143913382225
[X]: https://github.com/asenbanskaliev/ORBITAL/actions/runs/47006628379/job/143913382231
[O]: https://github.com/asenbanskaliev/ORBITAL/actions/runs/47006628379/job/143913382198
[R]: https://github.com/asenbanskaliev/ORBITAL/actions/runs/47013067546/job/143935581725
[Rlog]: https://github.com/asenbanskaliev/ORBITAL/actions/runs/47013067546/artifacts/15675937245
[N]: https://github.com/asenbanskaliev/ORBITAL/actions/runs/47013816501/job/143938145032
[Q]: https://github.com/asenbanskaliev/ORBITAL/actions/runs/47014270861/job/143939678377
[F]: https://github.com/asenbanskaliev/ORBITAL/actions/runs/47014747571/job/143941303623
[D]: https://github.com/asenbanskaliev/ORBITAL/actions/runs/47016491181/job/143947130745
[Dlog]: https://github.com/asenbanskaliev/ORBITAL/actions/runs/47016491181/artifacts/15677121766
[orbital]: https://github.com/asenbanskaliev/ORBITAL/pull/30
