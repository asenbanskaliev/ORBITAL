# C22-A — Diseño de matriz de misiones

**Estado: parcial; no es evidencia de ejecución ni de aceptación.** Se identifican
36 casos del inventario de C22-B; no se ha establecido un replay ejecutable ni
un timeout para cada recorrido real. Completar los campos marcados como
`pendiente` antes de ejecutar; no sustituirlos por valores supuestos.

## Contrato literal

El paquete de trabajo de V3.2 (`ciclos/C22.md:10`)
dice literalmente:

> Cada caso fija escena inicial, configuración, seed, entradas, reloj, checkpoints, estados esperados, criterio de éxito y timeout. Registrar replay o secuencia de entradas, telemetría, capturas, logs y exit status. Para no determinismo usar tolerancias e invariantes, no igualdad exacta de hash. Pruebas sin ventana para lo que soporten; pruebas con ventana real para entrada/render que lo requieran. Verificar que la prueba detecta un checkpoint fallido (control negativo desechable). No usar esperas ciegas: esperar señal/estado con límite y diagnóstico. Aislar perfil, cachés y proceso; no competir por foco de ventana.

Los nueve campos son **escena inicial, configuración, seed, entradas, reloj,
checkpoints, estados esperados, criterio de éxito y timeout**. El replay o
secuencia, la telemetría, las capturas, los logs y el exit status son registros
adicionales; no reemplazan esos nueve campos.

## Inventario y cobertura de campos existente

El inventario es el de `C22-B-EJECUCION.md:43-119`: diez pantallas, tres
desafíos, dos tutoriales, N1–N13 y C0–C7. Son puntos de comprobación, no 36
sesiones independientes. Los pasos 1–13 y P1–P9 del guion son trazabilidad
adicional, no otras 22 filas del inventario (`C22-R-REVISION.md:22-42`).

En cada fila siguiente, **Existente** indica qué campos ya se encuentran en su
fila del guion o de B; **Faltaba** enumera el complemento respecto de los nueve.
Una descripción parcial no equivale a una configuración reproducible.
Para evitar atribuir al guion valores que no fija, `E` significa escena, `G`
configuración, `S` seed, `I` entradas, `R` reloj, `C` checkpoints, `O` estados
esperados, `X` criterio de éxito y `T` timeout. La tabla de auditoría aplica la
misma lectura conservadora a cada caso: O y X existen como expectativa textual;
las acciones explícitas se señalan con I y los checkpoints explícitos con C.
Los demás campos no están fijados por caso de forma ejecutable.

| Casos | Existente por cada caso | Faltaba por cada caso |
| --- | --- | --- |
| Pantallas 1–10 | E, I, O, X | G, S, R, C, T |
| `challenge_10km`, `challenge_orbit`, `challenge_return` | I, O, X | E, G, S, R, C, T |
| `BuildTutorial`, `FlightTutorial` | O, X | E, G, S, I, R, C, T |
| N1–N13 | I, O, X | E, G, S, R, C, T |
| C0–C7 | C, O, X | E, G, S, I, R, T |

En B algunas filas citan banderas y literales, pero no una receta de recorrido
real con los nueve campos. Por ejemplo, su timeout de 180 s se refiere a cada
escena automatizada (`C22-B-EJECUCION.md:28-36`); no establece el límite de una
sesión humana completa. N12 del guion y B describe el defecto histórico: el
criterio corregido es el de `C22-R-REVISION.md:64-84`.

## Valores y fuentes compartidos

Cada fila de la matriz incorpora los siguientes campos; una referencia a una
sección no convierte en ejecutado lo que esa sección describe.

* **Configuración:** perfil y cachés aislados del jugador y proceso exclusivo;
  ninguna prueba debe escribir sobre los datos reales. Para desafíos, el
  progreso inicial y el JSON de ejemplo son los de `C22-GUION.md:86-120`.
  Pendiente: concretar la preparación exacta, diseño de nave y estados previos
  específicos donde la fila no los fije. Cierre y reapertura comparten el
  mismo perfil aislado; los demás casos no comparten estado por defecto.
* **Seed:** pendiente: fijar y registrar la semilla efectiva de terreno y
  comprobar que el perfil la aplica. La existencia de semilla predeterminada
  no demuestra que todos los perfiles y escenas de estos casos la utilicen.
* **Reloj:** pendiente: fijar el control de tiempo y tolerancias del caso. En
  particular, los cinco segundos de P6 son duración esperada, no un reloj
  controlado. Esperar señales o estados con límite y diagnóstico; no usar
  esperas ciegas.
* **Replay:** pendiente: no se encontró una grabación ni una secuencia
  temporizada completa de entrada real. La columna Entradas proporciona
  acciones de diseño, no un replay ejecutable. Conservar la secuencia real
  aplicada y su cronología al ejecutar.
* **Timeout:** pendiente: fijar límite por transición y límite total para
  recorridos reales; documentar diagnóstico al vencer. No extrapolar los 180 s
  de B a recorridos humanos.
* **Registro:** conservar cronología, telemetría pertinente, capturas cuando
  correspondan, log y código de salida; registrar `no aplica` con motivo sólo
  si un artefacto efectivamente no procede. No se asigna `no aplica` a seed,
  reloj ni replay sólo porque sus valores aún se desconocen.
* **Éxito:** se exige cumplir todos los estados y checkpoints de la fila, con
  tolerancias e invariantes para física; no basta el literal histórico de B.
  Cuando haya archivos, comparar estado previo y posterior del perfil aislado.

## Matriz por caso

Columnas: **Escena** es el inicio; **Entradas / checkpoint** identifica acciones
y observaciones; **Estado esperado / éxito** define el resultado. Configuración,
seed, reloj, replay, timeout y registro son los campos compartidos anteriores;
en cada fila siguen pendientes las concreciones indicadas allí. Los identificadores
P y C remiten a `C22-GUION.md:132-170`, los N a `:179-193`.

| Caso | Escena | Entradas / checkpoint | Estado esperado / éxito |
| --- | --- | --- | --- |
| Pantalla 1 | Menú | Construir; P1, C0 | Aviso separado 16 px; entrada al editor; sin escritura de C0. |
| Pantalla 2 | Editor | Seleccionar piezas de inicio en paleta | Se seleccionan sin colocación involuntaria. |
| Pantalla 3 | Editor | Construir cuatro piezas conectadas; Enter; P2–P3, C1 | Con mando, diseño válido y guardado de cuatro piezas; sin mando, rechazo. |
| Pantalla 4 | Vuelo | Enter apoyado | Motor encendido y foto de reversión. |
| Pantalla 5 | Vuelo | W/S y A/D | Acelerador y giro responden; al soltar cesa el giro. |
| Pantalla 6 | Vuelo | Superar 1 000 m; P4, C2 | Despegue armado; fondos sin cambio; sin escritura por C2. |
| Pantalla 7 | Vuelo | Descender, F y contacto | Paracaídas desplegado; contacto en suelo o agua. |
| Pantalla 8 | Vuelo | Contacto remunerado; P5–P6, C3 | Carrera +198 y +1 misión antes de F5; aviso con fondos durante 5 s. |
| Pantalla 9 | Vuelo | F5; P7–P8, C5 | Partida y desafíos guardados; aviso de ruta; tras reinicio se conserva progreso. |
| Pantalla 10 | Vuelo | Esc; botón Menú principal | Pausa abierta y transición real al menú. |
| `challenge_10km` | Vuelo | Ascender a 5 000 y 10 000 m en orden | Dos pasos completos; desafío completo; premio del desafío 0. |
| `challenge_orbit` | Vuelo | Con 10 km completado, superar 40 km y cerrar órbita | Órbita cerrada con periapsis sobre el umbral indicado en guion §2; premio 0. |
| `challenge_return` | Vuelo | Con los dos anteriores completos: 1 000 m, arco 2 000 m, aterrizar en Earth con impacto >0 y ≤5 m/s | Cuatro pasos completos en orden; premio 0. |
| `BuildTutorial` | Editor | Seguir pasos de construcción en orden | Tutorial completo y progreso guardado. Secuencia detallada pendiente; fuente: `TutorialTests.ElTutorialDeConstruccion_CompletaEnOrden`. |
| `FlightTutorial` | Vuelo | Seguir tutorial de ascenso y regreso | Tutorial completo y progreso persistido en partida. Secuencia detallada pendiente; fuente: `TutorialTests.ElTutorialDeVuelo_CompletaConAscensoYRegreso`. |
| N1 | Editor | Enter sin módulo de mando | Permanece en editor y barra explica falta de mando; sin lanzamiento. |
| N2 | Editor | Enter con piezas desconectadas; repetir con solapadas | Cada diseño se rechaza con su motivo y sin lanzamiento. |
| N3 | Editor | Cargar de disco pieza bloqueada y pulsar Enter | Rechazo identifica la pieza; no se lanza. Preparación exacta pendiente. |
| N4 | Vuelo | Despegar, quedar bajo 1 000 m, contactar | Sin pago ni aviso; saldo y misiones sin cambio. |
| N5 | Vuelo | Cobrar, despegar y aterrizar otra vez en el mismo vuelo | No hay segundo pago ni incremento de misiones. |
| N6 | Vuelo | Empezar apoyado sin despegar y observar contacto | Sin pago; saldo y misiones sin cambio. |
| N7 | Vuelo | Destruir nave con desafío activo; repetir con desafío ya completo | Sin pago; activo fallido; completado permanece completo. |
| N8 | Vuelo | Con regreso activo, completar despegue y arco; amerizar | Pago de aterrizaje; ni `step_landing` ni `step_soft_touch` avanzan. |
| N9 | Vuelo | Contacto a más de 5 m/s; repetir con casco frágil | Paso suave no se cumple; el casco frágil se destruye. |
| N10 | Vuelo | Intentar condición de un paso posterior antes del primero | No avanza el paso posterior. |
| N11 | Vuelo | Iniciar con versión inválida; repetir con paso salteado | Cada archivo se rechaza entero; progreso vacío y aviso HUD. |
| N12 | Vuelo | Guardar en aire, cobrar, F9 y aterrizar otra vez; repetir carga directa según revisión | Sin segundo pago y sin segunda misión; no usar como éxito el doble cobro histórico. |
| N13 | Vuelo | Cobrar, avanzar desafío sin F5, cerrar y reabrir el mismo perfil; C7/P9 | Paso no guardado perdido; saldo y misión cobrados conservados. |
| C0 | Menú | Abrir camino al editor; comparar archivos | Ninguna escritura de los botones del camino. |
| C1 | Editor | Enter con diseño válido de cuatro piezas | `diseno.json` contiene las cuatro piezas antes de vuelo. |
| C2 | Vuelo | Despegar y superar 1 000 m; comparar archivos | Se arma en memoria; ninguna escritura por el umbral. |
| C3 | Vuelo | Aterrizar tras superar umbral, sin F5 | `carrera.json` refleja pago inmediato +198 y +1 misión. |
| C4 | Vuelo | Cumplir paso de desafío sin F5; comparar archivos | Avance en memoria; ningún cambio de progreso en disco. |
| C5 | Vuelo | F5 tras avance | `partida.json` y `desafios.json` reflejan el estado guardado. |
| C6 | Editor | F7 y compra o mejora | Se escriben `carrera.json`, `mejoras.json` y `desafios.json`; este último conserva lo leído de disco. Preparación de compra pendiente. |
| C7 | Vuelo | Cerrar sin F5 y reabrir; P9 | Se pierde el paso sólo en memoria y se conserva el saldo ya guardado. |

## Corte reproducible existente: sonda N12

La sonda `C22ReloadDoesNotPayAgain` de `game/Scripts/SelfTest.C22.cs` ya
ejercita parte de N12 mediante `--c22-test`, pero **no es el recorrido completo
del jugador ni convierte N12 en uno de los 36 casos completos**. Se deja esta
receta como punto de partida verificable, no como una ejecución nueva:

| Campo | Valor de la sonda existente |
| --- | --- |
| Escena y configuración | `res://Scenes/Main.tscn`, `--c22-test`; perfil aislado. La sonda crea un sistema Normal y una carrera nueva independientes de la escena. |
| Seed | `0` para el sistema de la sonda: `DefaultSolarSystem.Create` usa el preset Normal y el parámetro predeterminado `terrainSeed = 0`. No demuestra la seed del perfil de la escena. |
| Preparación | Nave con `capsule_small`, `tank_2x4` y `engine_hawk`, motor encendido; Moon, primer ángulo seco de 720 muestras y 1 100 m sobre el terreno. Archivos de partida en directorio temporal propio. |
| Reloj y límite | Cada paso de descenso avanza `0.02` s simulados; cada descenso permite hasta 60 000 pasos, condicionado por contacto o premio. El lanzador limita cada escena automatizada a 180 s; no es un límite aprobado para un recorrido humano. |
| Secuencia | Guardar con `ApplySaveKey(F5)`; descender y cobrar; cargar con `F9` y aplicar la marca del observador; guardar y cargar de nuevo, descender; cargar otra vez la primera partida y descender. No es una grabación de entrada real. |
| Checkpoints y éxito | Primera recompensa `198`; saldo inicial + `198`; ambas recompensas posteriores `0`, saldo sin cambios y una sola misión. También deben tener éxito los guardados y cargas comprobados por la sonda. |
| Registro | Líneas `C22TEST n12`, `C22TEST n12b`, resultado global y código de salida. La reproducción anterior y su control negativo están en `C22-N12-REPRODUCCION.md`; no son evidencia de esta edición. |

La sonda invoca directamente `ApplySaveKey` y el observador: no verifica el
despacho de teclado real ni una sesión completa con ventana. Tampoco registra
una cronología de eventos o capturas. Quedan pendientes esos artefactos, el
control negativo del checkpoint en el alcance final y la decisión sobre partidas
v5 sin foto indicada en el ítem 737. La reserva de Godot impide ejecutar aquí
la prueba; no se atribuye un resultado nuevo a esta receta.

## Impacto y siguiente decisión

* **36 casos inventariados; 0 completos para ejecución**, 0 con `no aplica`
  justificado y **36 pendientes de completar**. Se deja constancia de los
  campos no determinados, no se los declara inaplicables.
* La preparación exacta, reloj, semilla, secuencia reproducible y límites
  temporales necesitan diseño y verificación; la documentación examinada no
  proporciona esos valores para cada caso. Antes de ejecutar, el propietario
  debe decidir los límites de tiempo y el método de control de reloj y aprobar
  las condiciones reproducibles para ventana real. No se inventan esas
  decisiones ni se califica como PASS.
* La ejecución también debe aportar el control negativo desechable de
  checkpoint, evidencias y reproducción independiente exigidos por el paquete.
  Este documento no ejecutó Godot ni `dotnet`.

## Key Learnings

- Los nueve campos no incluyen al replay: el paquete lo exige además, o exige
  una secuencia de entradas registrada.
- Las 36 filas de B no son recorridos integrados independientes; sus literales
  no prueban por sí solos el camino completo.
- El doble pago de N12 es evidencia histórica del defecto, no el resultado
  esperado tras la corrección.
