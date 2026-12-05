# Referencias visuales del mar y el amerizaje

Acabado 2D propio para Godot Compatibility. Un campo de ondas gráfico en
longitud local de la esfera dibuja la línea del agua y alimenta las dos
muestras bajo el casco. La pose sólo cambia el dibujo tras un amerizaje
confirmado por el simulador. La espuma breve y su origen animado no alteran
velocidad de impacto, suelo, profundidad real, masa, fuerzas ni flotación
física. La pausa congela todo con el reloj de simulación. El acabado reducido
conserva el mar plano, sin añadir balanceo.

| Referencia consultada | Idea, no dependencia |
| --- | --- |
| [Godot4 Weather System 2D](https://github.com/gregrylivingston/Godot4---Weather-System-2D) | Reflejo dirigido, espuma y facetas 2D. |
| [Godot Floatable Body](https://github.com/ueshita/godot-floatable-body) | Leer varias muestras bajo el objeto en vez de animarlo con un oscilador ajeno al agua. |
| [Ocean3D Lite](https://github.com/Ocean3D-Org/ocean3d-lite) | Compartir la onda dibujada con el muestreo visual, sin incorporar su renderer 3D. |

No se incluyen código, activos ni dependencias de las referencias. La
dirección de iluminación proviene de la estrella del sistema del juego.
El banco nativo conserva mar diurno, ocaso, noche, costa, cápsula con agua,
control en suelo seco y Luna, A/B de acabado anterior/nuevo y una secuencia
sin interpolación que cruza el contacto.
