# Estudio visual 2D: Tierra y Luna

Comparación de una vista de vuelo local: costa, océano abierto y relieve lunar. El banco busca un **encuadre común** a partir de las muestras realmente proyectadas de cada material y conserva altura, escala, simulador y tiempo al conmutar cada par. Las vistas de mapa y órbita alta quedan fuera: no extrapolar. Se guarda cada framebuffer nativo y una copia de revisión en gris.

En la copia temporal, se añaden capas tonales dentro de las máscaras originales de terreno y agua; la iluminación de la capa del estudio tiene una dirección de referencia común. La atmósfera de la escena y la iluminación existente se conservan. No se toca el código ni los recursos normales de juego. El agua seguirá quedando tapada por el terreno donde corresponda. Se verifican cobertura de agua/tierra, contraste en gris, cielo exterior intacto en la región muestreada y estabilidad del estado físico. La mediana CPU mide envío de comandos de terreno, no coste GPU, FPS ni comparaciones con otros workflows.

Referencias de observación, no incluidas como recursos ni texturas:
- [NASA Blue Marble](https://science.nasa.gov/svs/blue-marble-2002/): separación de costa, aguas someras y océano.
- [NASA CGI Moon Kit](https://science.nasa.gov/svs/cgi-moon-kit/): lectura por luces y sombras del relieve sin depender del color.
- [Godot: dibujo 2D personalizado](https://docs.godotengine.org/en/stable/tutorials/2d/custom_drawing_in_2d.html): prueba con polígonos y proyección nativos, sin otro motor ni dependencias.

La segunda pasada reduce el número de llamadas de dibujo: una banda interna continua por material, con color por vértice, un máximo de ocho lotes adicionales por cuadro y el coste medido aparte del render GPU. La primera pasada, con polígonos pequeños repetidos, mostró el encuadre pero no se recomienda por coste o claridad visual.
