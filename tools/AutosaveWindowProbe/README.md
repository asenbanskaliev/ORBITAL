# Tirón de autoguardado en ventana

Se exportan los dos SHA fijados en el workflow, con la misma sonda temporal de
marcas (no son los binarios de distribución). En el mismo runner Windows se
ejecutan en orden ABBA y se crea un perfil nuevo en cada ejecución. El flujo
normal de `Main._Process` dispara el autoguardado real; la única aceleración
es colocar su reloj justo antes de vencer. No se fija FPS ni se mide sólo el
tiempo de la API. Se registra el intervalo entre dos fotogramas renderizados
que contiene el comienzo de la captura, otros ocho anteriores y 24 posteriores.
Una generación de calentamiento se excluye; las 12 medidas sustituyen una
ranura existente y verifican que el archivo publicado de 25 naves y 525 piezas
se vuelve a abrir completo y en orden.

`fases.csv` separa la captura JSON, la validación/preparación del sobre, la
escritura durable (incluida la rotación) y la latencia total. Registra el hilo que
captura y el que escribe; la escritura se mide también cuando sale del hilo
principal. `comparacion.csv` conserva p95, p99 y peor frame de cada bloque
por separado. Con sólo 12 disparos, p95 y p99 de **ese** fotograma son por
rango más cercano el máximo: no son estimaciones poblacionales. Los 396
intervalos de ventana por bloque describen el entorno del disparo, no 396
disparos independientes. No se afirma una mejora por un único bloque ni por
el tiempo de escritura aislado.

La concurrencia del selector con la publicación y el tiempo de cierre son
pruebas separadas: abrir el selector durante la ventana añadiría su coste al
que se intenta atribuir al autoguardado. Esta auditoría no las certifica.
