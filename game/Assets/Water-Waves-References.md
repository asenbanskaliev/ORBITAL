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

## Lectura del mar en primer plano

El acabado revisado reemplaza las manchas del atlas cercano por profundidad
azul y bandas breves de caras, sombras y crestas de arista fina. Los trenes
avanzan en coordenadas de distancia visual y sus bandas se comprimen hacia
el horizonte. El reflejo se rompe en facetas, concentrado en el rumbo del Sol.
El modo reducido sigue disponible. El banco conserva como control exacto el
acabado difuso, con la misma máscara y cámara; sólo se comparan sus materiales.

El contacto de casco y la onda breve quedan separados del tren visual. Cuando
se conecte la superficie del núcleo, el borde y la línea húmeda tomarán las
mismas muestras radiales del contacto, y el pulso único leerá el primer aumento
de volumen sumergido y el impulso del evento, no el ruido de la superficie.

Se consultaron también el [manual de Godot CanvasItem](https://docs.godotengine.org/en/stable/tutorials/shaders/shader_reference/canvas_item_shader.html)
y la [serie de agua de GDQuest](https://www.gdquest.com/tutorial/godot/shaders/introduction/chapter/).
Las capas se componen con geometría 2D original en Compatibility, no con código
de esos recursos ni con un shader que altere la máscara.
