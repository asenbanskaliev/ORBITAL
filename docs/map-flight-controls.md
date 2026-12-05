# Pilotaje desde el mapa orbital

El menú inferior plegable separa el giro mantenido, el acelerador del motor y el reloj superior. La lectura «Morro» usa la orientación de la nave, no el vector de movimiento. Abrir la tira no enciende motores ni cambia el tiempo. Al explorar la carta del sistema, la tira se oculta y cancela el gesto activo; al volver al mapa de vuelo se muestra plegada. El encendido líquido es explícito y exige empuje cero; este panel nunca enciende etapas con motor sólido.

Inspiración visual y de agrupación: [NASA, controles de Orion](https://www.nasa.gov/missions/artemis/orion/how-to-fly-nasas-orion-spacecraft/) y [NASA, sistemas de tripulación](https://www.nasa.gov/reference/crew-systems/). Se toma la separación funcional entre mandos de orientación y otros mandos, no la apariencia de un panel físico. No se copian logotipos o recursos ni se identifica el controlador traslacional de Orion con el acelerador de ORBITAL.

El banco usa ratón nativo de Godot en la exportación de Windows, a 720p ES y 1080p EN. Comprueba comandos de giro, cambio real de actitud, consumo desde el mapa, bloqueo del motor con acelerador no nulo, reloj independiente, sistema, pausa, rieles, bloqueo con piloto activo y recuperación tras la señal de pérdida de foco de la ventana.

En la vista habitual ocupa una sola fila con los colores y bordes de los mandos del mapa. Al estrechar la ventana los mismos grupos se redistribuyen sin reducir las zonas de clic ni mover el reloj: el banco también prueba giro con ratón a 480×540.
