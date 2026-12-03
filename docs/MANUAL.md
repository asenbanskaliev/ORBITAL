# Manual del jugador

**Orbital Rocket Simulator (ORS)** — *Construye. Despega. Explora.*

Este manual explica cómo se juega la versión 0.1.0: qué hace cada tecla, qué
hace cada pieza y qué reglas están realmente implementadas. Todo lo que figura
aquí sale del código de este repositorio; cuando una mecánica todavía es
parcial, el manual lo dice en lugar de venderla como terminada. El núcleo de
simulación está probado; la experiencia de juego todavía está en desarrollo.

Unidades del juego: longitud en metros, masa en toneladas, empuje en
toneladas-fuerza (tf), ISP en segundos y tiempos en segundos. Una celda de la
rejilla de construcción mide 1 m.

## 1. Cómo se juega

### 1.1 Construir en el editor

El editor arma la nave celda por celda sobre una rejilla de 1 m. La paleta
agrupa las 30 piezas por categoría: mando, tanque, motor, estructura,
aerodinámica, utilidad, separador, atraque y RCS.

| Acción | Cómo |
| --- | --- |
| Colocar una pieza | Clic izquierdo sobre la celda |
| Borrar una pieza | Clic derecho sobre la celda |
| Rotar la pieza elegida | `R` (cuatro pasos de 90°) |
| Activar o desactivar la simetría | `X` |
| Borrar toda la nave | `Supr` |
| Lanzar | `Enter` |
| Guardar el diseño | `F5` |
| Cargar un diseño | `F9` |
| Abrir la tienda de mejoras | `F7` |
| Volver al menú | `Esc` |

Con la simetría activa cada colocación agrega dos instancias reflejadas
respecto del eje central. La pieza que se está colocando aparece en la línea de
estado con su rotación actual.

`Enter` solo lanza si la estructura es válida: el editor muestra "ESTRUCTURA
VALIDA" o la lista de errores, y mientras haya errores el lanzamiento no
ocurre. Al lanzar se guarda el diseño, de modo que el cohete sigue disponible
aunque el vuelo salga mal.

La carrera impone una segunda condición: cada pieza tiene un precio y solo se
puede colocar si está desbloqueada. La partida arranca con 1200 créditos y el
precio de una pieza es una base por categoría más 10 créditos por tonelada de
masa seca. Las piezas bloqueadas se compran desde la paleta.

**Cuándo cobras una misión.** Alcanza al menos 1.000 m sobre el terreno con la
nave y vuelve a aterrizar o amerizar sin destruirla. El primer contacto
válido acredita una misión pagada. Quedarte apoyado, rebotar sin otro ascenso
de 1.000 m o volver a cargar el mismo vuelo ya cobrado no concede otro premio.
No necesitas una nave nueva: un nuevo despegue que vuelve a alcanzar esa altura
y termina en otro contacto seguro permite volver a cobrar con la misma nave.

El contador «Misiones cobradas» de Carrera cuenta esos pagos, no los desafíos
de campaña. El premio se calcula a partir del precio medio del catálogo de
piezas pagables que una carrera nueva aún no tiene; este candidato otorga
198 créditos. Si no se puede escribir la carrera, el HUD avisa de que el
premio queda en la sesión y todavía no está guardado.

En guardados modernos, Continuar y F9 protegen el aterrizaje ya cobrado con
la marca del vuelo y el contador de carrera guardado: si el contador de la
carrera va por delante del de la partida cargada, el primer aterrizaje de esa
reanudación no se vuelve a pagar. Los guardados históricos sin esos datos no
tienen esta garantía. No cambia su compatibilidad.

`F7` abre la tienda de mejoras. Son seis, en tres ramas —control, protección
térmica y etapas— con una mejora de primer nivel y otra de segundo nivel en cada
una. Las de primer nivel no tienen requisito y cuestan menos que los créditos
iniciales; las de segundo nivel exigen la mejora anterior de su rama.

| Mejora | Costo (créditos) | Requiere | Qué desbloquea | Fuente |
| --- | ---: | --- | --- | --- |
| Control de actitud RCS | 250 | — | Propulsor RCS | `src/Ors.Core/Career/UpgradeTree.cs:65-73` |
| Protección térmica | 320 | — | Escudo térmico 2×1 | `src/Ors.Core/Career/UpgradeTree.cs:74-81` |
| Etapas desacoplables | 380 | — | Separador 2×1, Estructura 1×4 y Cono aerodinámico 2×2 | `src/Ors.Core/Career/UpgradeTree.cs:82-89` |
| Atraque orbital | 700 | Control de actitud RCS | Puerto de atraque 1×1 | `src/Ors.Core/Career/UpgradeTree.cs:95-104` |
| Aterrizaje de precisión | 600 | Protección térmica | Pata de aterrizaje | `src/Ors.Core/Career/UpgradeTree.cs:105-114` |
| Energía solar | 650 | Etapas desacoplables | Batería 1×1 y Núcleo de sonda | `src/Ors.Core/Career/UpgradeTree.cs:115-124` |

De las seis, solo «Aterrizaje de precisión» cambia la física del vuelo:
multiplica por 1,5 (`src/Ors.Core/Career/PrecisionLandingRules.cs:28`) la
tolerancia de impacto de las patas, que en el catálogo es de 12,5 m/s
(`src/Ors.Core/Parts/PartCatalog.cs:567`), y no la del resto de las piezas (ver
1.7). Las otras cinco no tienen ningún efecto en vuelo: su única consecuencia
es dejar colocar las piezas que desbloquean.

La dificultad elegida se aplica a la pieza en el momento de colocarla: la nave
guarda la definición ya escalada. Cambiar de dificultad no reescala una nave
que ya está construida.

### 1.2 Lanzar

`Enter` en el editor abre el vuelo con la nave apoyada en la superficie. Ya en
vuelo, `Enter` enciende los motores de la etapa activa y, si la nave está en
modo "apoyada", además despega. En ese mismo momento se toma la foto que usa
`F4` para revertir al lanzamiento. En vuelo libre, `Enter` sirve para volver a
encender motores después de un corte o de una separación.

`Espacio` separa la etapa activa. El HUD muestra la etapa actual como
"Etapa n/total".

### 1.3 Volar

`W` y `S` mueven el acelerador, que sube y baja a un ritmo de 0,8 por segundo
(aproximadamente 1,25 s de recorrido completo). `A` y `D` piden el giro, pero
la nave solo gira si hay de dónde sacar el par: la propia pieza de mando (toda
cápsula, asiento o núcleo de sonda gira la nave con el motor apagado), los
propulsores RCS, el cardán de un motor encendido o aletas con aire. El giro y el
empuje dependen además de
que la nave tenga control: una cápsula sin tripulante adentro no responde,
mientras que un núcleo de sonda vuela solo.

`P` activa el ascenso automático (el piloto de ascenso orbital), que hace toda
la inserción: arranque vertical, giro gradual hacia el horizonte, corte del
motor cuando el apoapsis llega a 100 km, espera en costa y quema prógrada para
circularizar. Otra pulsación lo apaga y devuelve el mando manual.

El HUD de vuelo resume la telemetría en la esquina superior izquierda y, debajo,
las líneas que solo tienen sentido en el momento. La sección 1.8 detalla cada
una. Los modos de vuelo son "vuelo", "rieles", "apoyada", "amerizada" y
"destruida".

`T` sube un escalón la escala de tiempo, `,` baja un escalón y `R` vuelve a
tiempo real. Hay hasta cuatro escalones de física (×1, ×2, ×3 y ×5), limitados
por el ajuste de tiempo acelerado, y diez escalones de rieles; en rieles la nave
se propaga por su órbita en lugar de integrar fuerzas. Bajar un escalón conserva
el camino recorrido: de ×5 baja a ×3 y de ×3 a ×2, mientras que `R` vuelve a ×1
de una sola vez.

`Esc` pausa y reanuda: abre el menú de pausa, que ofrece continuar, guardar,
cargar, volver al editor y salir al menú principal. `F5` guarda la partida y `F9`
la carga. `F4` vuelve a la foto del lanzamiento. `F2` silencia o reactiva el
audio.

`F4` no es un retroceso de treinta segundos: el juego guarda una sola foto, la
del lanzamiento, y la reemplaza al volver a lanzar. Los dos cortes que el núcleo
conoce (30 s y 3 min) devuelven esa misma foto, así que no tienen tecla propia:
atarlos a una tecla haría lo mismo que `F4` después del corte y lo prohibiría
antes. Deshacer treinta segundos de vuelo pediría una foto tomada treinta
segundos atrás, y de historia detrás del instante actual el juego guarda cero
segundos (180 s para el corte largo).

Hay dos ayudas que no son simulación y conviene saberlo:

- `F6` coloca la nave en una órbita circular de 100 km sobre el cuerpo actual,
  en sentido prógrado. Es un teletransporte: ni un lanzamiento ni una vista.
- `F7` deja la nave apoyada en la superficie del cuerpo actual, en la longitud
  donde está. Sobre el mar ameriza: la nave entra en el agua en vez de quedar
  congelada encima. Es la otra mitad del mismo teletransporte y tampoco es una
  vista. No elige cuerpo: el salto es al que ya es central, igual que `F6`.
- `E` abre el editor y abandona el vuelo en curso.

### 1.4 Mapa y vista del sistema

`M` alterna el modo mapa, que dibuja la órbita actual y los cuerpos. `V`
alterna la vista del sistema, que muestra la jerarquía completa. `+` y `-`
hacen zoom; el zoom va de 0,02 a 64.

`Tab` recorre los cuerpos que orbitan el cuerpo actual y los usa como destino:
desde la Tierra, la Luna y el asteroide cercano; desde otro planeta, sus lunas.
Al final del ciclo deja la selección vacía. El destino elegido queda fijado y
el HUD muestra su plan de transferencia cuando hay uno.

### 1.5 Nodos de maniobra

| Tecla | Acción |
| --- | --- |
| `N` | Crea un nodo en el próximo apoapsis (o 60 s adelante si la órbita es abierta) |
| `J` / `L` | Suma o resta 50 m/s en el eje prógrado |
| `I` / `K` | Suma o resta 25 m/s en el eje radial |
| `B` | Borra el nodo |
| `X` | Pone al piloto automático a ejecutar el nodo |

Crear un nodo exige estar en órbita. La órbita de referencia se congela al
crear el nodo, así que el plan no cambia mientras la nave sigue volando. `X`
vuelve a tiempo real, enciende la etapa activa y quema hasta completar el
delta-v; sin motor en la etapa activa no hay quema posible. Al terminar, el
nodo se borra solo.

### 1.6 Transferencias

`Tab` elige el destino y `G` inicia la transferencia. Hacen falta dos cosas:
un destino elegido (un cuerpo que orbite el actual) y estar en órbita; si falta
una, el HUD explica cuál. El plan calcula la ventana de salida, el delta-v de
salida y de llegada, el tiempo de viaje y la captura en el destino. El piloto
de transferencia ajusta la escala de tiempo por su cuenta y devuelve el control
al terminar.

### 1.7 Aterrizar y amerizar

Al tocar el terreno la nave pasa al modo "apoyada" y su velocidad se anula. El
impacto se evalúa con la velocidad de llegada: la tolerancia que manda es la
de la pieza más frágil que siga unida, y la nave entera se destruye si el
golpe supera cuatro veces esa tolerancia. Por eso conviene mirar qué se lleva
colgado: un propulsor RCS aguanta solo 2,5 m/s y puede condenar a una nave que
aterrizaría bien con piezas más resistentes.

La mejora «Aterrizaje de precisión» del árbol de carrera multiplica por 1,5 la
tolerancia de las patas —de 12,5 a 18,75 m/s— y no la del resto de las piezas.
El umbral catastrófico sigue saliendo de la pieza más frágil que siga unida, así
que una pata más resistente no salva a una nave que lleva algo más débil.

El agua perdona más: la tolerancia de impacto se multiplica por 3 y la nave
entra en modo "amerizada", donde la flotabilidad decide si flota o se hunde.
El HUD informa la causa de una destrucción: sobrecalentamiento de una pieza o
impacto con la velocidad registrada.

`F` despliega el paracaídas de todas las piezas que lo tengan. Hace falta aire
con densidad suficiente, una velocidad relativa al aire entre 3 y 250 m/s, que
quede algún paracaídas cerrado y que la nave no esté destruida ni apoyada en el
suelo. No hay una altura mínima para desplegar. El despliegue tiene dos fases:
media apertura primero (el 10 % del área, 25/250) y apertura total por debajo
del 20 % de la altura máxima de despliegue, es decir, por debajo de 500 m de
referencia escalados por el factor de paracaídas del cuerpo. También se puede
desplegar una pieza concreta con `clic izquierdo` sobre ella.

### 1.8 Qué te dice el HUD

El HUD es solo texto: no dibuja nada sobre la nave y no intercepta el clic sobre
las piezas. La telemetría va en la esquina superior izquierda, los avisos
temporales debajo y la ayuda de controles apoyada en el borde inferior; los
avisos se borran solos a los 5 s. `F1` abre la bitácora de vuelo en la columna derecha: las últimas ocho muestras del historial (tiempo, altura, velocidad y combustible), el total de muestras guardadas y, cuando el buffer se llenó, el aviso de que se descartan las viejas; es una consulta, así que también responde con la pausa abierta y no se apila con la telemetría.

Cada línea aparece solo si tiene algo que informar: una nave sin globo no
muestra la línea del globo y una nave fría no muestra la de temperatura. La
tabla sigue el orden en que las líneas se apilan en pantalla; la fila del aviso
de acople aclara en su última columna que ese texto no se apila con la
telemetría.

| Línea del HUD | Qué informa | Cuándo aparece |
| --- | --- | --- |
| `Altura 1.25 km` | Altura sobre la superficie del cuerpo actual. Cuenta la superficie del agua, así que una nave que flota no muestra altura negativa. Se escribe en m, km o Mm según la magnitud. | Siempre. |
| `Velocidad 142 m/s   (vertical 38   horizontal -137)` | Velocidad total relativa al cuerpo actual y sus dos componentes: vertical, positiva al ascender, y horizontal. | Siempre. |
| `Descenso: 22 m/s   terminal 53 m/s   frenando` | Velocidad de caída de ahora y velocidad terminal del modelo de arrastre, cada una con su unidad y la segunda señalada como terminal. La terminal sale de la masa, la gravedad, la densidad del aire, el área frontal, el paracaídas desplegado y el multiplicador del cuerpo. | Solo con aire, y solo si la nave no está apoyada, amerizada ni destruida. |
| `apoapsis 100.00 km   periapsis 98.00 km` | Apoapsis y periapsis de la órbita instantánea, medidos sobre el radio del cuerpo. | Cuando el estado actual define una órbita. |
| `sin orbita` | No hay órbita que informar: la nave está quieta, cae en vertical, la geometría es degenerada, la energía no es finita o la excentricidad cae en la banda de la parábola. | En lugar de la línea de apoapsis y periapsis. |
| `Combustible 4.50 t   masa 9.20 t   delta-v 3120 m/s` | Combustible que queda, masa total y delta-v estimado con ese combustible. | Siempre. |
| `Etapa 1/2   empuje max 52.0 tf   empuje/peso 1.28` | Etapa activa, empuje máximo de los motores encendidos de esa etapa y relación empuje-peso. Los dos números describen el mismo empuje máximo: no bajan cuando se baja el acelerador. El empuje va en toneladas-fuerza (tf) para no confundirlo con la masa en toneladas del resto de la línea; un booster sólido encendido aporta su empuje completo. La relación usa ese mismo empuje máximo y la gravedad de superficie del cuerpo. | Siempre. |
| `Modo vuelo   tiempo x2` | Modo de vuelo y multiplicador de la escala de tiempo. Los modos son `vuelo`, `rieles`, `apoyada`, `amerizada` y `destruida`; la primera palabra ya dice si la nave está en física o en rieles, así que la escala no repite esa información. | Siempre. |
| `[piloto automatico]` | Marca al final de la línea de Modo: el piloto de ascenso `P` sigue volando. | Mientras dura el ascenso automático; desaparece al llegar a órbita. |
| `[anclada]` | Marca al final de la línea de Modo: la nave está anclada al suelo como base. | Mientras la nave siga anclada. |
| `[dano: Capsula pequena 72%]` | Marca al final de la línea de Modo: la pieza unida más dañada y la integridad que le queda, en porcentaje. El nombre va sin acentos. | Cuando alguna pieza unida baja del 90 % de integridad. |
| `Temperatura 620° / tolerancia 400°   SOBRECALENTANDO` | Temperatura de la pieza más caliente, en grados sobre el ambiente, y tolerancia de la pieza más frágil que sigue unida. La advertencia final aparece por encima del 70 % de esa tolerancia. | Cuando alguna pieza supera 1°. |
| `Booster solido 21.4/30.0 s (71 %)   encendido, no se apaga` | Quema que le queda al booster y el total de la nave, con el porcentaje. El estado dice si sigue ardiendo (`encendido, no se apaga`), si ya se agotó (`encendido, agotado`) o si todavía no encendió (`sin encender`). | Si la nave lleva un booster sólido unido. |
| `Globo: sustentacion 74 s   sustentando` | Tiempo de sustentación que le queda al globo. El estado dice si sustenta, si tiene reserva pero no hay atmósfera (`sin sustentacion (hace falta atmosfera)`), si la bolsa está purgada con `clic izquierdo` y conserva la reserva (`sin sustentacion (bolsa purgada)`) o si se le acabó el gas (`desinflado`). | Si la nave lleva un globo. |
| `Energia: 96/120 unidades   generacion 1.00 unidades/s` | Carga eléctrica almacenada sobre la capacidad total, en unidades, y lo que la nave genera por segundo. La batería es energía guardada, no un caudal. | Si la nave lleva una batería unida. |
| `Ruedas: traccion 40.00 tf   traccionando` | Tracción que las ruedas ofrecen en toneladas-fuerza y estado. La tracción no es un número fijo: es la fricción de cada rueda por el peso que le toca, así que crece con la masa de la nave y cambia con la gravedad del cuerpo. La batería que las mueve no se repite acá: va en la línea de energía. | Si la nave lleva ruedas. |
| `Aletas: 12.25 kNm   alabeando izq` | Par total que las aletas unidas aportan, en kN·m y siempre en valor absoluto: el sentido del giro lo dice el estado. Crece con la densidad del aire y con el cuadrado de la velocidad. Los estados son `sin aire` si la densidad no supera 1×10⁻⁵, `neutras` si hay aire pero no hay par que mostrar (eje en cero, nave sin mando o en reposo) y `alabeando izq` o `alabeando der` según el sentido pedido. | Si la nave lleva una aleta unida. |
| `Paracaidas: 2 plegados   area 12.00 m2   abre entre 3 y 250 m/s` / `Paracaidas: 2 desplegados   area efectiva 12.00 m2   apertura total` | Cuántos paracaídas lleva y en qué estado. Plegados, informa el área que sumarían y la ventana de velocidad en la que el núcleo acepta el despliegue; desplegados, el área efectiva de la fase en curso y si es `apertura parcial` o `apertura total`, y cuántos siguen plegados. | Si la nave lleva un paracaídas unido. |
| `Torre: 1 torre   armada` / `Torre: 1 torre   armada, sin poder abortar   <motivo del nucleo>` / `Torre: 1 torre   usada o desprendida` | Estado de la torre de escape: `armada` cuando el aborto está disponible, `armada, sin poder abortar` seguido del motivo que informa el núcleo, o `usada o desprendida` cuando ya no queda ninguna torre unida. El núcleo no distingue un aborto de una torre perdida por calor o por separar su etapa: las dos dejan el mismo estado, y el texto las nombra juntas. | Si la nave lleva una torre de escape, aunque ya esté desprendida. La cuenta nombra las torres unidas, o el total cuando ya no queda ninguna. |
| `Carenado: 1 puesto   separa a 2.00 m/s` / `Carenado: separado   se separo a 2.00 m/s` | Estado del carenado: `puesto` mientras sigue unido, con la velocidad a la que se separa, o `separado` con la velocidad a la que se separó. Esa velocidad es la que aplica el vuelo a los fragmentos: 2 m/s de separación base por el multiplicador de fuerza del vuelo (1,0). Con varios carenados la cuenta y el verbo acompañan el número (`2 puestos separan`). | Si la nave lleva un carenado, aunque ya esté desprendido. |
| `Sonda: masa 0.20 t   genera 0.50 unidades/s` | Masa seca del núcleo de sonda unido y la energía que genera. | Si la nave lleva un núcleo de sonda. |
| `RCS: 2 propulsores   empuje 3.00 tf   autoridad 2.50   combustible etapa 4.50 t   listo` | Cuántos propulsores lleva, el empuje declarado sumado de todos ellos, la autoridad de giro que aplica el simulador, el combustible de la etapa activa —que es el que drena— y el estado: `sin mando`, `sin combustible`, `sin energia` o `listo`. | Si la nave lleva un propulsor RCS unido. |
| `Anillo: giro 0.700 rad/s   gravedad 9.80 m/s2   girando` | Velocidad angular del anillo y la gravedad que genera en su borde interior. El estado es `girando` o `detenido`. | Si la nave lleva un anillo de gravedad. |
| `EVA Tripulante 1: propelente 100/100   rumbo +45°` | Mochila del tripulante que está afuera y hacia dónde mira, de -180° a 180°. El oxígeno no se repite acá: aparece en la línea de tripulación. | Mientras haya un tripulante afuera. |
| `Acople: en rango` / `Acople: falta 1.2 m` / `Acople: acerca 0.4 m/s` / `Acople: gira 17 grados` | Señal de acople con la nave vecina más cercana. Dice `en rango` cuando se cumplen las tres condiciones de atraque —2 m entre puertos, 2 m/s de velocidad relativa y 10° de error de ángulo— y, si falla alguna, el motivo con la cifra: lo que sobra de distancia, la velocidad relativa que sobra o el ángulo que falta girar. Si fallaran dos condiciones a la vez gana la distancia, después la velocidad y después el ángulo, que es el orden en que se resuelve una aproximación. | Con un puerto de atraque unido y otra nave no destruida en el mismo cuerpo cuyos puertos queden a 50 m o menos; con varias vecinas gana la del puerto más cercano. Sin puerto en la vecina no hay línea. |
| `Acople con Modulo: masa 9.20 t.` | Aviso temporal debajo de la telemetría, no una línea de ella: el acople se consumó. Nombra la nave que se fusionó y la masa total que quedó en la anfitriona, la misma cifra que publica la línea de combustible. La señal `Acople:` se apaga en ese mismo paso, porque la otra nave sale de la flota, así que este aviso es la única confirmación de que el atraque ocurrió y no de que se perdió una nave. | Durante cinco segundos después del acople consumado; después se borra solo, como el resto de los avisos. |
| `Nodo en 43 s: prograde +50   radial 0   total 50 m/s   quema 12.3 s` | Maniobra planificada: cuánto falta, el delta-v de cada eje, el total y la duración de la quema. Sin motor en la etapa activa la duración dice `sin motor encendido`. | Mientras haya un nodo creado. |
| `Destino Luna: dv 3120 m/s (+3080 + 40)   viaje 61.5 h   ventana en 3.2 h` | Transferencia planificada al destino elegido: salida, llegada, tiempo de viaje y espera hasta la ventana. Sin ventana próxima, ese tramo dice `sin ventana proxima`. | Con destino elegido y plan calculado. |
| `Salto a la ventana: 912 s` | Aviso temporal debajo de la telemetría: cuánto tiempo adelantó `Shift` + `G`, medido en el simulador y no en el plan, así que dice lo que pasó de verdad. Si la propagación se cortó antes de la ventana —la trayectoria cruza la atmósfera o el terreno— el aviso cambia a `Salto cortado en N s: la trayectoria cruza la atmosfera o el terreno.` y no llama llegada a lo que no llegó. La regla de las cuatro guardas la decide `WindowJump.TryPlan` (`src/Ors.Core/Orbital/WindowJump.cs`). |
| `Destino Luna: sin plan (motivo)` | Hay destino pero no hay plan. El paréntesis nombra la causa que devuelve el planificador, no una frase fija. | Con destino elegido y sin plan calculado. |
| `… sin plan (hace falta estar en orbita)` | La nave no tiene órbita actual. | Antes de alcanzar órbita. |
| `… sin plan (el destino no tiene orbita)` | El destino elegido no orbita a nadie. | Con un cuerpo raíz elegido como destino. |
| `… sin plan (no se conoce la masa del cuerpo central)` | Falta la masa del cuerpo central. | Si el sistema cargado no la declara. |
| `… sin plan (la nave no tiene una orbita medible)` | El radio de la nave no es finito o no es positivo. | Con una órbita degenerada. |
| `… sin plan (el destino no tiene una orbita cerrada)` | El destino es hiperbólico: no hay Hohmann contra él. | Con un destino de escape. |
| `… sin plan (ya esta en la orbita del destino)` | Los radios de la nave y del destino difieren en menos de 1 m. | Ya en la órbita del destino. |
| `Mision: altura max 101.2 km   velocidad max 2310 m/s   calor max 480°   combustible 18.00 -> 2.30 t` | Resumen del vuelo tomado del historial, no del instante actual. | Cuando el registro ya tiene más de una muestra. |
| `Piloto quemando: 120/300 m/s   error de punteria 0.4°` | Fase del piloto de maniobra en español, delta-v ejecutado sobre el total y error de puntería. | Mientras el piloto de maniobra trabaja. |
| `Transferencia Luna: en viaje` | Destino y fase de la transferencia automática, en español. | Mientras la transferencia automática está en curso. |
| `Tripulacion 0/1 a bordo   Tripulante 1 afuera, oxigeno 512 s` | Cuánta gente hay adentro sobre el total y, si alguien salió, su oxígeno restante. | Si la nave lleva tripulación. |
| `Desafio Alcanzar 10 km: Ascender a 5 km sobre el terreno.` | Desafío activo y paso pendiente; al cerrarse dice `completado` o `fallido`, salvo que quede otro desafío: en ese caso pasa a mostrar el siguiente en ese mismo vuelo y un aviso temporal dice `Desafio <cumplido>: completado` y el paso del nuevo. El texto va sin acentos aunque el catálogo los lleve. | Siempre hay uno: se juega el primero del catálogo que no esté cumplido en el progreso guardado (`desafios.json`), en el orden altura, órbita y regreso; con los tres cumplidos queda el regreso. |
| `Fondos: 1396 creditos` | Créditos disponibles en la carrera; suben con el premio de misión de cada vuelo que vuelve a posarse (ver 1.1). | Siempre. |
| `Tutorial 2/4: Ascenso - Asciende por encima de los 1000 m de altura.` | Paso del tutorial de vuelo, con su título y su pista. | Mientras el tutorial esté activo y sin completar. |
| `SOBRECALENTAMIENTO: Motor Hawk supero su tolerancia` | Causa de la destrucción: una pieza se pasó de temperatura. | Solo en modo `destruida`, y solo si hubo sobrecalentamiento. |
| `IMPACTO A 42 m/s: la nave se destruyo` | Causa de la destrucción: el golpe, con la velocidad de impacto registrada. | Solo en modo `destruida` sin sobrecalentamiento. |

**Descenso y velocidad terminal.** La línea solo aparece con aire, porque en el
vacío no existe velocidad terminal: pide la misma densidad mínima que el
paracaídas y una terminal que sea un número positivo. El estado se decide
comparando la caída con la terminal:

| Estado | Cuándo |
| --- | --- |
| `ascendiendo` | La velocidad vertical es positiva: la nave sube. |
| `superando la terminal` | Cae más de un 5 % por encima de la terminal. |
| `casi terminal` | Está dentro del 5 % alrededor de la terminal. |
| `frenando` | Cae por debajo de ese margen. |

El margen del 5 % evita que el texto parpadee entre "frenando" y "superando la
terminal" cuando la nave ya llegó al equilibrio. La terminal no es un valor
fijo de la nave: depende de la densidad del aire, así que baja a medida que la
nave cae y el aire se espesa, y cambia en cuanto se despliega el paracaídas.
Una nave ascendiendo con aire muestra `ascendiendo`, con la caída en 0.

**El estado de las ruedas.** La línea informa la batería y un estado que se
decide en este orden de prioridad: `sin contacto` si la nave no está apoyada,
`sin mando` si no responde a los controles, `sin energia` si no queda batería,
`detenidas` si hay batería pero las flechas no piden tracción, y `traccionando`
solo con contacto, mando, batería y la flecha apretada.

**La tracción de las ruedas.** El número de `tf` es la tracción disponible, no
un valor fijo de la pieza: sale del coeficiente de fricción de la rueda (1,0) por
la carga que le toca. La carga es el peso de la nave —masa por gravedad local—
repartido por igual entre todas las ruedas unidas. Por eso una nave de 40 t con
una sola rueda anuncia unos 40 tf, mientras que un vehículo ligero cuyo peso lo
lleva la propia rueda sigue en 0,5 tf, y la misma rueda rinde menos en la Luna
que en la Tierra. El reparto es parejo: no se mira dónde está cada rueda ni qué
parte del peso soporta de verdad.

**Cuándo siguen apareciendo las líneas de piezas.** Las líneas de piezas
existen mientras la pieza siga en la nave: un booster ya agotado sigue mostrando
`encendido, agotado` y un globo sin gas sigue mostrando `desinflado`. El globo
distingue el caso de tener gas sin aire, donde informa
`sin sustentacion (hace falta atmosfera)` en lugar de sustentar. Dos líneas van
más allá de la pieza unida: la torre sigue informando `usada o desprendida`
después del aborto y el carenado informa `separado` con la velocidad a la que se
separó, porque en los dos casos la pieza sale de la nave y el jugador necesita
saber que ya no la tiene.

**El marcador del piloto automático.** `[piloto automatico]` no es una bandera
que el HUD guarde: se deriva de la fase real del piloto de ascenso. Por eso
desaparece solo cuando el núcleo da la inserción por completada, aunque la
escena todavía conserve la referencia al piloto. En la práctica, la marca se
apaga al llegar a órbita porque no queda nada que volar, no porque el HUD se
haya quedado sin piloto.

**Las fases de los pilotos.** El piloto de maniobra informa `en espera`,
`alineando`, `quemando`, `terminado` o `abortado`: esperando el momento del
encendido, girando para apuntar, quemando, terminada o abortada por falta de
motor o de combustible. La transferencia automática informa `esperando ventana`,
`quemando la salida`, `en viaje`, `subiendo el periapsis`, `frenando para entrar
en orbita`, `llegada completada` o `abortada`: esperando la ventana de salida,
quemando la salida, en crucero, subiendo el periapsis del destino para no
impactarlo, frenando ahí para quedar en órbita, llegada o abortada. El HUD
traduce los nombres internos del núcleo: el jugador no ve `Waiting`, `Coast` ni
el resto de los identificadores en inglés.

## 2. Controles

Esta es la tabla de fábrica que muestra el HUD en vuelo, tal como la
genera `ControlsText` (`game/Scripts/Hud.cs:273`). Las teclas de vuelo se
pueden reasignar en **Ajustes > Teclas**; el HUD y el despacho usan el mapa
guardado, así que la tabla cambia con la reasignación.

| Teclas | Acción |
| --- | --- |
| `W` / `S` | Acelerador |
| `A` / `D` | Giro |
| Flechas izquierda / derecha | Ruedas (tracción) |
| `Espacio` | Separar etapa |
| `Enter` | Lanzar o encender los motores de la etapa activa |
| `Retroceso` | Abortar el lanzamiento |
| `T` | Subir un escalón la escala de tiempo |
| `,` | Bajar un escalón la escala de tiempo |
| `R` | Volver a tiempo real |
| `P` | Ascenso automático: enciende los motores, despega y llega a una órbita de 100 km |
| `M` | Mapa |
| `V` | Vista del sistema |
| `Tab` | Elegir destino |
| `+` / `-` | Zoom |
| `N` | Crear nodo de maniobra |
| `J` / `L` | Delta-v prógrado (+50 / −50 m/s) |
| `I` / `K` | Delta-v radial (+25 / −25 m/s) |
| `B` | Borrar nodo |
| `X` | Ejecutar nodo |
| `G` | Iniciar transferencia |
| `Shift` + `G` | Saltar al instante de la ventana de salida del plan activo: el instante que la línea `Destino` ya publica como `ventana en N h`, no una espera simulada. El salto es una propagación por rieles del vuelo hasta esa hora y la escena devuelve el warp a como estaba. Sin plan no mueve el reloj y avisa `No hay plan de transferencia.`; con la ventana ya pasada avisa `La ventana de salida ya paso.`; y si la ventana queda más lejos que el tope de warp del juego (250 000 s, unas 69 h: un paso de simulador en el escalón más alto de la escalera) avisa `La ventana queda fuera del tope de warp.` en vez de simular el salto. |
| Flechas arriba / abajo | Traslación en el eje del morro con el RCS: la flecha arriba empuja hacia el morro y la de abajo hacia la cola, sin girar la nave. Gasta el mismo propelente de la etapa activa y la misma batería que el giro, y solo responde si el propulsor está unido, hay combustible en la etapa y queda energía |
| `Shift` + flechas izquierda / derecha | Traslación lateral con el mismo RCS: la flecha derecha empuja hacia el costado derecho y la izquierda hacia el izquierdo, sin girar la nave, y mientras `Shift` está apretado la rueda no recibe esas flechas. Gasta el mismo propelente y la misma batería que el eje del morro |
| `F` | Desplegar el paracaídas con aire (necesita atmósfera) |
| `C` | Cambiar de nave |
| `Y` | Soltar una sonda a 25 m (crea otra nave con sonda, puerto y tanque) |
| `U` | Trasvasar combustible desde una nave atracada |
| `O` | Pasar a la etapa de arriba el combustible que quede en la etapa activa, sólo si el tanque de arriba tiene hueco (trasvase dentro de la propia nave) |
| Clic izquierdo completo | Activar la pieza señalada al soltar, sin arrastrar |
| `E` | Ir al editor |
| `F4` | Revertir al lanzamiento (una sola foto: no hay retroceso de 30 s) |
| `F1` | Abrir o cerrar la bitácora de vuelo (las últimas ocho muestras del historial) |
| `F6` | Salto a órbita de 100 km (teletransporte; no es una vista) |
| `F7` | Salto a la superficie del cuerpo actual, en la longitud donde está la nave (teletransporte; sobre el mar ameriza) |
| `F5` | Guardar |
| `F9` | Cargar |
| `F2` | Audio |
| `H` | Salir o volver de la EVA |
| `Esc` | Pausa |

Un clic izquierdo en la vista de vuelo ejecuta la acción disponible al soltar sobre la misma pieza, sin arrastrar. Por ejemplo, permite desplegar un
paracaídas, encender un motor, separar un carenado, hacer girar un anillo de
gravedad, inflar o desinflar un globo, anclar o soltar la base, y reabastecer o
reparar a una nave vecina.

`C` recorre las naves en vuelo. `Y` suelta una sonda a 25 m: crea otra nave
compuesta por un núcleo de sonda, un puerto de atraque y un tanque, para poder
practicar la aproximación. `U` trasvasa 0,5 t de combustible desde otra nave
atracada a la activa.

`O` es el otro trasvase: el que ocurre dentro de la propia nave. Pasa a la etapa
de arriba todo el combustible que quepa de lo que quede en la etapa activa, que
es la que se descarta en la siguiente pulsación de `Espacio` y se llevaría su
combustible consigo. Toma el tanque de la etapa activa con más combustible y lo
vacía en el tanque de arriba con más hueco; si el de arriba está lleno o la
etapa activa está seca, el aviso dice por qué y no se mueve nada. Los motores no
necesitan esta tecla para funcionar: el drenaje ya toma de todos los tanques
unidos a la nave. `O` sirve para conservar combustible al separar una etapa, no
para que un motor seco vuelva a encender.

El límite, con la cifra: los tanques se crean llenos, así que en la nave de la
partida rápida el de arriba arranca con sus 18 t y no queda hueco. El primer `O`
contesta «El destino ya está lleno.» y no mueve nada, y lo mismo a mitad del
ascenso mientras la etapa de arriba siga intacta; después de separar ya no hay
etapa por encima («no hay un tanque arriba de la etapa activa»). La tecla trabaja
en cuanto la etapa de arriba tenga hueco: cuando esa etapa haya quemado parte de
su combustible o cuando una nave atracada haya reabastecido con `U` una etapa
seca. No hay trasvase hacia abajo a propósito: el combustible que baja a la
etapa activa se va con la etapa que se descarta y, como esa bajada abre hueco
arriba, la pulsación siguiente lo devolvería, de modo que la tecla quedaría
invertible y no conservaría nada.

### Controles de la EVA

Con `H` el tripulante sale de la nave. Mientras esté afuera aparece una línea
extra en la ayuda y **la nave deja de responder**: `W` y `S` empujan a la
persona en el eje en que mira, y `A` y `D` la giran. La nave no responde porque
la cápsula se quedó sin tripulante adentro (si la nave lleva además un núcleo
de sonda, ese mando no necesita tripulación y la nave sigue respondiendo). El
empuje y el giro gastan la misma mochila.

| Teclas | Acción con un tripulante afuera |
| --- | --- |
| `W` / `S` | Empujar en el eje de la mirada |
| `A` / `D` | Girar |

### Controles del editor

| Teclas o clic | Acción |
| --- | --- |
| Clic izquierdo | Colocar la pieza elegida |
| Clic derecho | Borrar la pieza de la celda |
| `R` | Rotar 90° |
| `X` | Alternar simetría |
| `Supr` | Borrar toda la nave |
| `Enter` | Lanzar |
| `F5` / `F9` | Guardar / cargar el diseño |
| `F7` | Tienda de mejoras |
| `Esc` | Volver al menú |

## 3. Piezas

Las 30 piezas del catálogo. La masa seca no incluye combustible; el empuje y
el ISP solo existen en las piezas que empujan. Los valores son los de la
dificultad Normal: la dificultad elegida los escala al colocar la pieza.

| Pieza | Categoría | Masa seca (t) | Empuje / ISP | Para qué sirve |
| --- | --- | ---: | --- | --- |
| Cápsula pequeña | Mando | 4,00 | — | Mando tripulado para 1 persona, genera 1,0 u/s de energía y aguanta 1000 °C y 12,5 m/s. Sin tripulante adentro no responde. |
| Núcleo de sonda | Mando | 0,20 | — | Mando sin tripulación: vuela solo y genera 0,5 u/s. Es la pieza de mando más liviana. |
| Tanque 1×2 | Tanque | 0,50 | — | 4,50 t de combustible (la masa seca es el 10 % de la húmeda). |
| Tanque 2×4 | Tanque | 2,00 | — | 18,00 t de combustible. |
| Tanque 2×8 | Tanque | 4,00 | — | 36,00 t de combustible; mantiene la misma densidad de la familia. |
| Tanque 4×8 | Tanque | 8,00 | — | 72,00 t de combustible; el depósito grande de una primera etapa. |
| Motor Kolibri | Motor | 0,50 | 15 tf / 260 s | Motor chico de etapa superior; cardán de 5°. |
| Motor Hawk | Motor | 3,50 | 120 tf / 240 s | Motor medio; cardán de 4°. |
| Motor Valiant | Motor | 2,00 | 40 tf / 280 s | Motor de 3×3 con buen ISP; cardán de 3°. |
| Motor Frontier | Motor | 6,00 | 100 tf / 290 s | El mejor ISP del catálogo; cardán de 4°. |
| Motor Titan | Motor | 12,00 | 400 tf / 240 s | Motor grande de primera etapa; cardán de 2°. |
| Propulsor RCS | RCS | 0,05 | 1,5 tf / 120 s |  consume 2 u/s de batería. Es la pieza más frágil: 2,5 m/s de impacto. |
| Booster sólido 1×2 | Motor | 2,00 | 60 tf / 225 s | 8,00 t de grano que se queman en 30 s. Ignición única, empuje fijo y no se apaga. |
| Estructura 1×1 | Estructura | 0,06 | — | Une piezas; aguanta 400 °C y 12,5 m/s. |
| Estructura 1×4 | Estructura | 0,20 | — | Columna de 4 m para separar motores y etapas. |
| Anillo de gravedad 4×2 | Estructura | 1,20 | — | Gravedad artificial por giro (9,8 m/s² a 2 m de radio) al activarlo con `clic izquierdo`; consume 4 u/s y tarda 2 s en llegar a régimen; otro clic izquierdo lo detiene. No es una pieza dla referencia medida. |
| Tubería de combustible 1×1 | Estructura | 0,10 | — | Hoy solo cambia el orden en que se drenan los tanques; no agrega alcance (ver 4.7). |
| Rueda 1×1 | Estructura | 0,50 | — | Tracciona solo con contacto, control y batería. La tracción es su propio peso como fricción: 0,5 tf si solo se carga a sí misma a 1 g —en otro cuerpo escala con la gravedad local— y el peso de la nave repartido entre las ruedas si la lleva. Gasta 1 u/s y no pasa de 20 m/s. |
| Torre de escape 1×2 | Estructura | 1,50 | — | Aborto con `Retroceso`: entrega 20 t·m/s de impulso y se gasta en un solo uso. |
| Separador 2×1 | Separador | 0,18 | — | Corta la pila y separa con un impulso de 2,5 m/s. |
| Carenado 2×2 | Aerodinámica | 0,15 | — | Tapa lo que tiene debajo: una pieza tapada no enciende. Se separa en fragmentos con `clic izquierdo` con 2 m/s de separación base. |
| Cono aerodinámico 2×2 | Aerodinámica | 0,10 | — | Remata la punta. El área frontal la fija la pieza más ancha de la nave, así que un cono del mismo ancho no cambia el arrastre. |
| Aleta pequeña | Aerodinámica | 0,07 | — | Superficie de control: solo genera par con aire y aguanta 900 °C. |
| Paracaídas 2×1 | Utilidad | 0,12 | — | Campana de 6 m². Se despliega con `F` con aire, entre 3 y 250 m/s de velocidad relativa al aire. La apertura total ocurre por debajo de 500 m. |
| Globo 2×2 | Utilidad | 0,40 | — | Sustenta solo con atmósfera y tiene 90 s de gas. No levanta una cápsula tripulada. |
| Escudo térmico 2×1 | Utilidad | 0,35 | — | Tolera 6000 °C y 12,5 m/s: es lo que hace sobrevivible un reingreso. |
| Pata de aterrizaje | Utilidad | 0,10 | — | Tolera 12,5 m/s, o 18,75 m/s con la mejora «Aterrizaje de precisión». No tiene muelle ni amortiguación propia; solo aporta su tolerancia. |
| Batería 1×1 | Utilidad | 0,08 | — | Almacena 120 unidades de energía. No genera. |
| Módulo de base 2×2 | Utilidad | 1,80 | — | Es la pieza que convierte una nave apoyada en base. Con `clic izquierdo` la nave se ancla («Anclar base») y, si no hay ninguna visita atendible en el vuelo, el mismo toque ofrece «Soltar base». Anclada y con una visita atendible —apoyada a 5 m o menos en el mismo cuerpo—, el mismo toque ofrece el servicio: «Reparar desde base» si esa nave tiene piezas dañadas, hasta 0,2 de integridad por toque pagados con la batería de la base, o «Reabastecer desde base» si está sana, que pasa combustible de la base a un tanque de la visitante por toque. Tapa la pieza que tiene debajo: encima de un motor lo deja sin encender. |
| Puerto de atraque 1×1 | Atraque | 0,10 | — | Atraca cuando los puertos quedan a 2 m o menos, la velocidad relativa es de 2 m/s o menos y el error de ángulo es de 10° o menos. |

### 3.1 El módulo de base ofrece una acción por vez

Una pieza ofrece una sola acción en vuelo, y el módulo de base la elige por su
estado: sin anclar ofrece «Anclar base». Anclado y con una visita atendible en el
vuelo ofrece el servicio: «Reparar desde base» si esa nave tiene piezas unidas
dañadas —cada toque devuelve hasta 0,2 de integridad, un quinto de pieza, y cuesta
hasta 2 unidades de batería de la base— y «Reabastecer desde base» si está sana,
que llena un tanque de la visitante con el combustible de la base. Anclado y sin
ninguna visita atendible ofrece «Soltar base».

Una visita es atendible cuando está en el mismo cuerpo, apoyada en el suelo y con
los centros de masa a 5 m o menos de la base. El módulo filtra por esa condición:
una nave en otro cuerpo, una que vuela o una que quedó a más de 5 m no ocupan el
toque, así que la base ofrece «Soltar base» y se puede liberar sin depender de la
visitante. Por eso en esos casos el motivo del rechazo no aparece en pantalla: el
toque directamente suelta el anclaje y lo informa con el nombre de la acción. Con
la visitante sana y el tanque lleno, el módulo sigue ofreciendo «Reabastecer desde
base» y el toque devuelve el motivo sin soltar el anclaje.

## 4. Mecánicas

Las siete mecánicas que más cambian la forma de jugar, con lo que el código
realmente hace.

### 4.1 Booster de combustible sólido

El booster enciende una sola vez y no se apaga. Entrega 60 tf sin importar la
posición del acelerador, quema sus 8 t de grano a ritmo constante y se agota
exactamente a los 30 s. No responde a `W`/`S`, no se puede apagar a mitad de
quema y no alimenta a los motores líquidos ni recibe combustible de ellos.

La ignición se rechaza si la pieza no está unida, si ya encendió, si no le
queda carga o si está tapada por otra pieza. No hay una tecla de ignición
aparte: `Enter` enciende los motores de la etapa activa, incluido su booster, y
`clic izquierdo` sobre la pieza enciende esa pieza concreta, sea de la etapa que
sea. El HUD muestra el tiempo de quema restante y el estado: "sin encender",
"encendido, no se apaga" o "encendido, agotado".

### 4.2 Ruedas

Una rueda solo empuja cuando la nave está apoyada en el suelo, cuando la nave
responde a los controles y cuando queda batería. La tracción no es un número
fijo: es la fricción de la rueda contra el suelo, o sea un coeficiente de 1,0
por la carga que le toca. La carga sale de repartir el peso de la nave —masa por
gravedad local— por igual entre las ruedas unidas. Por eso una nave de 40 t con
una rueda dispone de unos 40 tf, mientras que un vehículo ligero cuyo peso lo
lleva la propia rueda sigue en 0,5 tf, y la misma rueda rinde menos donde la
gravedad es menor. El reparto es parejo y no mira dónde está cada rueda.

La pendiente cuenta. La gravedad tira cuesta abajo con la parte que el suelo no
sostiene, así que subir cuesta más que el llano y bajarla rinde más. Sin pedido
de tracción, el freno de rodadura de 2 m/s² hace de rozamiento estático: sostiene
cualquier cuesta cuya componente de gravedad no le gane, y eso pide una pendiente
de 2/g, unos 11,5° en un cuerpo de 1 g. El relieve de los cuerpos grandes del
sistema por defecto queda por debajo: con un radio de 3,3 km o más, el generador
no permite pendientes de más de 3,9°. Los cuerpos chicos sí tienen laderas
fuertes —el asteroide cercano llega a 49,9° y Deimos a 12,9°—, pero su gravedad
es tan baja (0,034 y 0,054 m/s²) que la componente tangencial no pasa de
0,03 m/s² y el freno las sostiene igual: una nave aparcada no se va sola; una
ladera de verdad sí la baja. Cada rueda consume 1 unidad de batería por segundo
y la rodadura no pasa de 20 m/s. La fuerza se aplica en el centro de masa: la
rueda traslada la nave pero no la hace girar.

 El HUD informa la tracción
disponible en tf y el estado: "sin contacto", "sin mando", "sin energia",
"traccionando" o "detenidas". La batería que las mueve tiene su propia línea,
`Energia`, que también aparece en una nave sin ruedas.

### 4.3 Globos

El globo sustenta solo donde hay atmósfera. Con una densidad de aire superior a
1×10⁻⁵, inflado y con gas, empuja con la fórmula de Arquímedes: volumen
desalojado por densidad del aire por gravedad, recortado al 40 %. Un globo de
2×2 se infla a 8 m de diámetro, unos 1005 m³, y rinde cerca de 19,7 kN en la
superficie de la Tierra del sistema por defecto: suficiente para un globo sonda
y no para una cápsula tripulada de 4 t.

La reserva es de 90 s de sustentación y se gasta solo mientras el globo
sustenta, es decir, un segundo de gas por segundo de vuelo con aire. En el
vacío no se consume nada y tampoco hay empuje.

### 4.4 Sistema de escape (LES)

`Retroceso` dispara el aborto. Hace falta una torre de escape unida, una
cápsula y control de la nave. El aborto apaga los motores de la etapa activa,
desprende la torre y todo lo que queda debajo de la base de la cápsula —lo que
está encima sigue con ella— y entrega el impulso del grano de la torre de una
sola vez: 20 t·m/s, que sobre una cápsula de 4 t dan 5 m/s de separación.

El uso es único porque la torre se va con los escombros: una vez usado, no
queda sistema de escape que disparar, y esa condición sobrevive a guardar y
cargar la partida. Las piezas desprendidas quedan como escombros con cuerpo
propio.

### 4.5 Superficies de control

La aleta genera par solo con aire. El par crece con la densidad y con el
cuadrado de la velocidad, y también exige que la nave tenga control y que el
eje de giro no sea cero. Sin aire no hay par: en el vacío la aleta no endereza
ni estabiliza nada.

El coeficiente es el de una placa plana (0,5) y el brazo de presión es de 2 m.
El par no se recorta por masa: la inercia de la nave ya reparte el efecto. El
piloto automático `P` es de ascenso, no un estabilizador de actitud, así que la
aleta solo responde al eje que se pide con `A` y `D`.

### 4.6 EVA

`H` saca al tripulante y `H` lo devuelve. Para salir, la nave tiene que estar
apoyada o amerizada, o moverse a menos de 1 m/s; además tiene que haber
tripulación, una pieza de mando con tripulación y nadie afuera. Mientras el
tripulante está afuera, una cápsula sin nadie adentro no responde a los
controles; un núcleo de sonda, que no exige tripulación, sí.

Afuera, el tripulante cae con la gravedad del cuerpo actual y se apoya en la
superficie en lugar de atravesarla. La mochila da 2 m/s² de empuje con `W`/`S`
y 1 rad/s² de giro con `A`/`D`. El empuje consume 5 unidades por segundo, el
giro 3, y la misma mochila de 100 unidades alcanza para 20 s de empuje
continuo. La velocidad angular se recorta a 2 rad/s y decae sola, así que un
toque de más no deja al tripulante girando toda la misión.

El oxígeno dura 600 s. Si se agota, el tripulante queda perdido. Para volver a
entrar hay que estar a 3 m o menos de la escotilla y con la nave a menos de
1 m/s. Al volver, la mochila se llena por completo: la nave no descuenta
combustible por ese repostaje, porque todavía no tiene un tanque de EVA propio.

### 4.7 Tubería de combustible

La tubería **hoy solo reordena el drenaje**. El motor ya drena todos los
tanques unidos a la nave, sin importar la etapa, así que una tubería no agrega
un tanque que de otro modo quedaría seco: los tanques que alcanza pasan a
drenarse después de los que la unión ya alcanzaba. El RCS ni siquiera la usa,
porque se alimenta solo de la etapa activa.

En la práctica: 0,10 t de masa y un cambio de orden que rara vez se nota. No
se debe comprar como una forma de alimentar un motor aislado, porque hoy no lo
hace.

## 5. Dificultades

El menú ofrece cuatro presets: Fácil, Normal, Difícil y Realista. Normal,
Difícil y Realista son los tres dla referencia medida; Fácil es propio de
este proyecto. Los valores de abajo son los del código.

| Magnitud | Normal | Difícil | Realista |
| --- | ---: | ---: | ---: |
| ISP de los motores | ×1,0 | ×1,0 | ×1,5 |
| Masa seca de los tanques | ×1,0 | ×1,0 | ×0,25 |
| Masa seca de los motores | ×1,0 | ×1,0 | ×0,5 |
| Radio de los cuerpos y distancias orbitales | ×1 | ×2 | ×20 |
| Altura de las atmósferas | ×1,0 | ×1,6666667 | ×3,3333333 |
| Curva de caída de la atmósfera | ×1,0 | ×1,5 | ×3,0 |
| Umbral de velocidad de calentamiento | ×1,0 | ×0,8 | ×1,0 |
| Área efectiva de los paracaídas | ×1,0 | ×0,85 | ×1,0 |

Normal es el preset neutro: no escala nada. Difícil no toca el ISP ni las
masas de las piezas y pone la dureza en el mundo: el planeta mide el doble y su
atmósfera crece 1,67 veces, así que queda relativamente más fina. Además
castiga más el calor (×0,8) y el paracaídas (×0,85). Realista alarga el planeta
veinte veces, deja la atmósfera en 3,33 y además aligera los tanques al 25 % y
los motores al 50 %, a cambio de un ISP 1,5 veces mayor.

Algunos cuerpos chicos declaran su propia escala de radio, que reemplaza a la
global: Deimos, Mimas, Miranda y Phobos pasan a ×2 en Difícil y a ×11 en
Realista, mientras otros ocho cuerpos chicos se quedan en ×1. En Realista la
Luna declara además gravedad ×1,141. La gravedad de superficie se conserva en
el resto de los cuerpos.

**Advertencia sobre Realista:** la gravedad de superficie se conserva pero el
radio crece ×20, y la velocidad orbital en la superficie crece con la raíz del
producto gravedad por radio. Ese factor es √20 ≈ 4,47. El mismo cohete que en
Normal llega a órbita no llega en Realista: no es una dificultad de puntería,
es un mundo mucho más grande con las mismas piezas. Para jugar Realista hay
que rediseñar la nave con más etapas y más delta-v, y aprovechar el ISP
multiplicado.

## 6. Qué es de la referencia y qué es propio

Este proyecto usa *la obra de referencia* solo como referencia de
comportamiento observable. No se copia código, arte, audio ni datos binarios.
La procedencia de cada número está auditada en `analisis/PROCEDENCIA.md`; este
es el resumen para el jugador.

**Transcrito dla referencia medida:**

- Empuje, ISP y masa seca de los cinco motores líquidos, y masa del RCS.
- Masas húmedas de los tanques, con la fracción seca del 10 %, salvo el 2×8:
  el referencia le da 50 t y el catálogo usa 40 t para conservar la densidad de
  2,5 t por celda de la familia.
- Los tres niveles térmicos (400 / 1000 / 6000 °C) y los tres de impacto
  (2,5 / 5,5 / 12,5 m/s) de la referencia. No todas las piezas usan esos niveles: los
  tanques y la torre llevan 9 m/s, la rueda 12 m/s, la aleta 900 °C y 8 m/s y el
  anillo 800 °C y 6 m/s.
- Sistema solar de 40 cuerpos, atmósferas, agua en Tierra y Titán, y el nivel
  del mar anclado al radio del cuerpo.
- Parámetros del paracaídas: 2500 m de altura máxima, 250 m/s de velocidad
  máxima, 3 m/s de mínima y la apertura total al 20 % de la altura.
- `el factor de area a volumen` y `el multiplicador de sustentacion` del globo, y el comportamiento de la
  rueda: solo tracciona con contacto.
- Masas del LES y los tres presets de dificultad Normal, Difícil y Realista,
  con sus factores de radio, atmósfera y piezas.
- El comportamiento del booster sólido (ignición única, empuje fijo), aunque
  no sus números.

**Decisión propia, sin dato en la referencia:**

- Empuje e ISP del booster sólido (60 tf / 225 s) y su duración de 30 s, que
  sale de la fórmula del propio original con esos valores.
- Impulso del LES: grano derivado de la masa seca y 40 m/s de velocidad de
  escape efectiva.
- Coeficiente de fricción de la rueda y su modelo (1,0, con 0,5 tf de
  referencia), consumo de 1 u/s, tope de 20 m/s, frenado de 2 m/s² y la
  componente tangencial de la gravedad en la pendiente.
- Masa, tamaño, inflado ×4 y reserva de 90 s del globo.
- Coeficiente y brazo de la aleta (0,5 y 2 m), y sus 900 °C y 8 m/s.
- Todo el modelo eléctrico: 120 unidades de batería, generación de la cápsula
  y la sonda, y los consumos del RCS, la rueda y el anillo.
- Anillo de gravedad, aleta y globo como piezas del catálogo: las mecánicas
  existen en la referencia, las piezas no. La tubería sí figura en el referencia
  (filas 846 y 847), pero sin categoría de paleta; la categoría `Structural` es
  propia.
- Precios, fondos iniciales, árbol de mejoras y catálogo de desafíos.
- El preset Fácil completo, los multiplicadores de calor y de paracaídas, el
  perfil del océano y el tope de la escala de tiempo.

La lista completa, con el motivo de cada elección, está en
`analisis/PROCEDENCIA.md`. Las diferencias mecánicas que quedan abiertas están
en

**El idioma.** La interfaz del juego está en español y no hay opción para
cambiarla: ningún menú ofrece ese cambio. El núcleo sí lleva la tabla inglesa
completa —22 entradas, exactamente las mismas claves que la española, con una
prueba que falla si falta cualquier traducción— pero las cadenas inglesas no se
muestran en ninguna pantalla. El menú de pausa, que abre con `Esc` en vuelo, sí
pide seis claves de la tabla (`pause.*`: título, continuar, guardar, cargar,
volver al editor y menú principal), así que el texto de esos botones vive en
`Localization` y no en `PauseMenu.cs`. Ofrecer el cambio de idioma exige
traducir antes el HUD y el editor, que todavía escriben sus textos a mano:
hacerlo sólo en el menú dejaría media interfaz en cada idioma. Por eso la tabla
queda como preparación verificada, no como función disponible.
