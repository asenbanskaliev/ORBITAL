# Pilotaje desde el mapa orbital

El menú inferior plegable separa el giro mantenido, el acelerador del motor y el reloj superior. La lectura «Morro» usa la orientación de la nave, no el vector de movimiento. Abrir la tira no enciende motores ni cambia el tiempo. Al explorar la carta del sistema, la tira se oculta y cancela el gesto activo; al volver al mapa de vuelo se muestra plegada. El encendido líquido es explícito y exige empuje cero; este panel nunca enciende etapas con motor sólido.

Inspiración visual y de agrupación: [NASA, controles de Orion](https://www.nasa.gov/missions/artemis/orion/how-to-fly-nasas-orion-spacecraft/) y [NASA, sistemas de tripulación](https://www.nasa.gov/reference/crew-systems/). Se toma la separación funcional entre mandos de orientación y otros mandos, no la apariencia de un panel físico. No se copian logotipos o recursos ni se identifica el controlador traslacional de Orion con el acelerador de ORBITAL.

El banco usa ratón nativo de Godot en la exportación de Windows, a 720p ES y 1080p EN. Comprueba comandos de giro, cambio real de actitud, consumo desde el mapa, bloqueo del motor con acelerador no nulo, reloj independiente, sistema, pausa, rieles, bloqueo con piloto activo y recuperación tras la señal de pérdida de foco de la ventana.

En la vista habitual ocupa una sola fila con los colores y bordes de los mandos del mapa. Al estrechar la ventana los mismos grupos se redistribuyen sin reducir las zonas de clic ni mover el reloj: el banco también prueba giro con ratón a 480×540.

## Consola del mapa orbital

El dial ámbar y el ángulo «Morro» indican orientación, no el rumbo del movimiento. Las zonas curvas laterales conservan el giro mantenido; las teclas de vuelo anteriores no cambian. Las zonas con foco admiten Enter y se distinguen con un borde claro. El acelerador ha pasado a una palanca con marcas y mando de precisión −/+. Arrastrar la empuñadura cambia únicamente la consigna: pulsar el carril no salta a una potencia ni enciende motores. La orden de encendido sigue separada, requiere acelerador a cero y no activa sólidos ni etapas posteriores. El botón encendido cambia a un estado rojo con texto «Apagar motor». En la Carta se oculta la consola, y volver al mapa la deja plegada.

El control de reloj no se mueve ni comparte estados. Para una comparación A/B del mismo ejecutable, usar `ORS_DIAG_MAP_PILOT_CLASSIC=1` sólo en el proceso de control clásico. La consola de vuelo vive sólo en el mapa orbital; este cambio no crea controles de ratón en cabina.

## Presupuesto de maniobra

La ficha del nodo muestra la reserva ideal de los motores líquidos activables de la etapa, incluso apagados, la duración a plena potencia y el inicio centrado en el instante del nodo. Distingue necesidad de encender motores, ausencia de motores libres, falta de control, combustible insuficiente y tiempo de inicio pasado. El margen se muestra entre paréntesis. La lectura no enciende motores ni cambia la trayectoria. No incluye pérdidas por gravedad, giro, separación ni consumo de sólidos. El núcleo excluye el combustible sólido de la reserva líquida y conserva su masa en la estimación. La prueba nativa de mapa verifica la ficha y conserva las capturas del nodo.

## Ventanas de transferencia bajo demanda

Con un destino que orbita el cuerpo actual, abre Ventanas de viaje. La malla de 5×5 usa Lambert de cero revoluciones sobre las órbitas instantáneas de la nave y el destino. Cada número es el coste impulsivo ideal de salida y llegada en m/s; las filas son horas desde el instante de cálculo y las columnas son horas de viaje. Las casillas sin solución se deshabilitan. Seleccionar una casilla muestra las fechas y los dos costes; no crea un nodo, no enciende motores ni cambia el tiempo. La malla se recalcula sólo al abrir o pulsar Recalcular y se descarta al cambiar de nave, cuerpo, destino o vista. No promete una captura segura: apunta al centro del destino y no calcula obstáculos ni pérdidas. Se reserva espacio para las etiquetas y se comprueba selección por ratón en Windows.

## Recolocar un nodo con el ratón

En una órbita cerrada el anillo alrededor del rombo tiene una zona de selección de 28 px de diámetro. Arrastrarlo a otra dirección cambia la fecha al próximo paso por ese punto, conservando las componentes de impulso seleccionadas. La vista previa se recalcula sin consumir combustible ni iniciar el piloto. La suelta se recibe incluso sobre el HUD. La trayectoria abierta y los pilotos activos bloquean el gesto; las teclas anteriores se conservan. Se comprueba un arrastre real de ratón en el banco nativo.

## Aproximación mínima prevista

La ficha del destino, al abrir el menú orbital, muestra la distancia aproximada al centro del destino y el tiempo restante. El cálculo usa los tramos de la predicción actual, muestrea 64–512 intervalos por tramo y refina mínimos locales. No garantiza un mínimo global ni un encuentro seguro: ignora empuje, aire y terreno. En el mapa se marca con un círculo la posición de la nave y con un cuadrado la del destino al mismo instante, sólo si ambos quedan dentro de pantalla. Se recalcula al cambiar la predicción, la nave o el destino; se oculta al vencer o quitar el destino.
