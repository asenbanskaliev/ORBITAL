# REQUISITOS.md

Cada requisito tiene un criterio de aceptación verificable. La columna de estado
refleja solo lo comprobado con evidencia ejecutable.

## Requisitos funcionales

### Núcleo y coordenadas

| ID | Requisito | Criterio de aceptación | Estado |
| --- | --- | --- | --- |
| RF-01 | Vector 2D de doble precisión | Suma, escala, magnitud, normalización y rotación verificadas | Cumplido |
| RF-02 | Aritmética angular robusta | Normalización a (-π, π] y giro por camino corto verificados | Cumplido |
| RF-03 | Cuerpo rígido con torque | Fuerza descentrada genera rotación del signo correcto | Cumplido |
| RF-04 | Integración estable | Caída libre reproduce `v = g·t` en un paso | Cumplido |

### Órbitas

| ID | Requisito | Criterio de aceptación | Estado |
| --- | --- | --- | --- |
| RF-05 | Órbita desde estado | Posición y velocidad producen una cónica válida | Cumplido |
| RF-06 | Órbita desde elementos | Semieje, excentricidad y periapsis se recuperan | Cumplido |
| RF-07 | Propagación analítica | Un período completo vuelve al punto de partida | Cumplido |
| RF-08 | Conservación | Energía y momento angular constantes en la propagación | Cumplido |
| RF-09 | Órbitas abiertas | Excentricidad ≥ 1 implica sin período y apoapsis infinito | Cumplido |
| RF-10 | Solver de Kepler | Residual < 10⁻⁵ para e de 0 a 0.99 | Cumplido |

### Sistema solar

| ID | Requisito | Criterio de aceptación | Estado |
| --- | --- | --- | --- |
| RF-11 | Jerarquía de cuerpos | Exactamente una raíz; 40 cuerpos en el sistema por defecto | Cumplido |
| RF-12 | Esfera de influencia | Laplace con multiplicador; Luna entre su radio y su órbita | Cumplido |
| RF-13 | Resolución de SOI | Salir de la SOI terrestre devuelve el Sol | Cumplido |
| RF-14 | Gravedad de cuerpo | Ley del cuadrado inverso y dirección hacia el centro | Cumplido |
| RF-15 | Atmósfera | Densidad decreciente y nula en el borde superior | Cumplido |
| RF-16 | Terreno determinista | Mismo cuerpo y ángulo dan la misma altura entre ejecuciones | Cumplido |
| RF-17 | Rotación superficial | Una vuelta completa en un período | Cumplido |

### Construcción de naves

| ID | Requisito | Criterio de aceptación | Estado |
| --- | --- | --- | --- |
| RF-18 | Catálogo de piezas | Ids únicos, búsqueda sin distinguir mayúsculas | Cumplido |
| RF-19 | Masa y centro de masa | Coinciden con el cálculo manual ponderado | Cumplido |
| RF-20 | Inercia | Positiva y creciente con la separación de las piezas | Cumplido |
| RF-21 | Etapas automáticas | Un separador cierra la etapa inferior | Cumplido |
| RF-22 | Separación en vuelo | Descarta piezas y enciende los motores de la etapa siguiente | Cumplido |
| RF-23 | Consumo de combustible | Flujo másico = empuje / ISP; la masa baja al mismo ritmo | Cumplido |
| RF-24 | Delta-v | Ecuación del cohete con ISP en segundos y g₀ = 9.8 | Cumplido |
| RF-25 | Conexiones entre piezas | Validación estructural: conexión, solapamiento y módulo de mando | Cumplido |
| RF-26 | Editor visual | Colocar, rotar, borrar y reflejar piezas sobre una rejilla | Cumplido |

### Vuelo

| ID | Requisito | Criterio de aceptación | Estado |
| --- | --- | --- | --- |
| RF-27 | Empuje direccional | Empuje en el eje local, con vectorización limitada | Cumplido |
| RF-28 | Arrastre | Oposición a la velocidad y crecimiento cuadrático | Cumplido |
| RF-29 | Paracaídas | Aumenta el arrastre más de diez veces | Cumplido |
| RF-30 | Aterrizaje | Impacto bajo la tolerancia deja la nave apoyada y quieta | Cumplido |
| RF-31 | Destrucción | Impacto sobre la tolerancia destruye la nave | Cumplido |
| RF-32 | Tiempo acelerado | 1×, 2×, 3×, 5× con física; rieles 5×, 25×, 100×… | Cumplido |
| RF-33 | Ascenso orbital | Un cohete de dos etapas alcanza órbita con periapsis sobre la atmósfera | Cumplido |
| RF-34 | Guardado de partidas | JSON legible con posición, velocidad, combustible, etapa y modo | Cumplido |
| RF-35 | Mapa orbital | Ver órbitas, cuerpo actual, destino y tramos futuros | Cumplido |
| RF-36 | Predicción de maniobra | Nodos con órbita resultante y ejecución automática | Cumplido |

### Presentación

| ID | Requisito | Criterio de aceptación | Estado |
| --- | --- | --- | --- |
| RF-37 | Ventana del juego | Proyecto Godot que abre y renderiza la nave | Cumplido |
| RF-38 | Cámara | Sigue la nave con escala adaptada a la altura y zoom manual | Cumplido |
| RF-39 | Controles | Acelerador, giro y etapas desde teclado | Cumplido |
| RF-40 | HUD | Altura, velocidad, apoapsis, periapsis, combustible | Cumplido |
| RF-41 | Menús | Menú principal, pausa en vuelo y flujo entre escenas | Cumplido |
| RF-42 | Sonido propio | Audio sintetizado en codigo, sin archivos ni recursos de terceros | Cumplido |
| RF-43 | Reingreso térmico | Superar la tolerancia desprende la pieza y su parte desconectada; la nave se pierde si se quema el mando | Cumplido |
| RF-44 | Ajustes de juego | Volumen, silencio, límite de física y dificultad térmica, persistidos | Cumplido |
| RF-45 | Nodos de maniobra | Planificar un Δv y ver la órbita resultante antes de ejecutarlo | Cumplido |
| RF-46 | Transferencias | Δv de salida y llegada, duración, fase y próxima ventana hacia un destino | Cumplido |
| RF-47 | Ejecución de maniobras | Un piloto orienta, quema y corta al llegar al Δv del nodo | Cumplido |
| RF-53 | Prediccion multi-cuerpo | El mapa muestra el cambio de esfera de influencia y la orbita siguiente | Cumplido |
| RF-52 | Transferencia automatica | Esperar ventana, salir, costear, apuntar periapsis y capturar sin intervencion | Cumplido |
| RF-51 | Disenio persistente | Guardar y cargar el cohete como plano, con tanques llenos al materializarlo | Cumplido |
| RF-50 | Vista del sistema | Encuadre del cuerpo actual con sus hijos, a escala que entra en pantalla | Cumplido |
| RF-49 | Llegada a otro cuerpo | Entrar en la esfera de influencia de un cuerpo hijo cambia el cuerpo central sin saltos | Cumplido |
| RF-48 | Tiempo acelerado seguro | No se acelera en rieles dentro de la atmósfera; el Δv no depende del warp | Cumplido |

## Requisitos no funcionales

| ID | Requisito | Criterio de aceptación | Estado |
| --- | --- | --- | --- |
| RNF-01 | Independencia del motor | `Ors.Core` compila sin referencias a Godot | Cumplido |
| RNF-02 | Cobertura de lo crítico | Física, órbitas y naves cubiertas por pruebas | Cumplido |
| RNF-03 | Reproducibilidad | La suite completa pasa en menos de un segundo | Cumplido |
| RNF-04 | Precisión numérica | Todo el núcleo en `double` | Cumplido |
| RNF-05 | Determinismo | Terreno y catálogo idénticos entre ejecuciones | Cumplido |
| RNF-06 | Rendimiento de simulación | Subpasos fijos de 0.05 s, sin costo por fotograma | Cumplido |
| RNF-07 | Sin material propietario | Sin código, arte ni audio del juego original en el repositorio | Cumplido |
| RNF-08 | Documentación en español | Este archivo y los seis restantes | Cumplido |
| RNF-09 | Portabilidad | Solo.NET 8 y Godot 4 como dependencias | Cumplido |
| RNF-10 | Extensibilidad | Piezas y cuerpos como datos, no como código | Cumplido |
