# Escape visual de ORBITAL

El efecto anterior era demasiado tenue y corto: la misma máscara y una caída suave desde la boca ocultaban casi toda la llama a potencia media. Esta revisión añade un núcleo visible y un halo decreciente. Con aire queda más estrecho y cálido; en órbita más ancho y difuso, sin una nube de humo. Son decisiones de ilustración, no un modelo de combustión, un motor real ni un cambio de rendimiento en el juego.

- [Demo 2D oficial de Godot](https://github.com/godotengine/godot-demo-projects/tree/master/2d/particles): separación entre núcleo y partículas, tomada solo como referencia (la demo no usa nuestro modo Compatibility).
- [Stylized 2D VFX Lite](https://godotengine.org/asset-library/asset/5564): ejemplos de composición de capas; no se descarga, copia ni importa un paquete estilizado.
- [CanvasItem de Godot](https://docs.godotengine.org/en/stable/tutorials/shaders/shader_reference/canvas_item_shader.html): base de dibujo de Godot 2D.
- [Foto del lanzamiento de Artemis I](https://www.nasa.gov/image-article/two-years-ago-artemis-i-liftoff/): contraste entre la parte luminosa y el borde difuso, solo referencia estética para la escena con aire.

Las máscaras se generan a demanda una vez por renderizador. Se dibuja un chorro por motor activo, con variación suave ligada al reloj del simulador. Se conserva el control anterior exclusivamente para A/B nativo. No se usa bloom global, humo de plataforma en órbita ni partículas de GPU. El banco de Windows compara mando medio y alto, corte, giro y separación visual de los tres chorros. Los ensayos del núcleo del juego cubren mando/consumo por motor líquido de fábrica, masa, gravedad y arrastre; no son una validación aeroespacial.

## Exploración de color y vapor de superficie

Las referencias visuales de [Ariane 6](https://www.esa.int/ESA_Multimedia/Videos/2024/07/Ariane_6_launch_montage_one_liftoff_many_views), [la plataforma de Artemis I](https://www.nasa.gov/humans-in-space/teams-assess-mobile-launcher-and-pad-after-successful-artemis-i-launch/), [la estela al contraluz](https://www.nasa.gov/image-article/nasas-space-x-crs-35-launch-jellyfish/) y [el humo del STS-98](https://science.nasa.gov/earth/earth-observatory/smoke-plume-1221/) sirven para distinguir contraste, contorno y contexto. No se usa una imagen ni el color como identificación de combustible. El núcleo sigue claro, el borde cálido se marca más con aire y en vacío la forma se vuelve pálida y suave.

El efecto de superficie es una máscara original de borde suave, dibujada hasta tres veces por nave, pegada al terreno de la escena. Solo se emite con aire, muy cerca de la superficie, con empuje y nave orientada hacia arriba. La máscara residual queda anclada y se desvanece en 1,75 segundos del reloj del juego después de la última emisión. No pretende simular química, arrastre de humo, viento ni una plataforma de agua. Se ensaya con la misma escena con y sin vapor, en pausa, con otro instante del reloj, al apagar y en el caso lunar. La [referencia de partículas CPU de Godot](https://docs.godotengine.org/en/stable/classes/class_cpuparticles2d.html) orienta las capas, pero se mantiene el dibujo original y barato compatible con un solo renderizador, sin dependencias.

Referencias de escenario: los estados de ensayo son preparados dentro del juego y no equivalen a una misión o lanzamiento completos.

## Plataforma y acabado de despegue

La escena normal de vuelo incorpora un basamento pintado sobre el terreno de partida y un cielo de horizonte solo cerca de ese punto. No son geometría de colisión ni afectan órbitas, calor, empuje o consumo. Los tres penachos conservan separación e incorporan núcleo claro, borde ámbar y ondulaciones propias en longitud y ancho. La estela registra puntos y reloj del juego, corrota con el aire y, junto al suelo, se abre en una nube con lóbulos aparentes. Al cortar, la llama desaparece y la nube queda gris antes de disiparse. Sin humo de plataforma en vacío.

La comparación se toma en Main.tscn con su HUD y el lanzamiento normal, en perfiles aislados, sin capturas prestadas. El mosaico de Artemisa II fue solo referencia de composición, sin publicar sus imágenes ni copiar piezas.

La posición de la silueta se alinea al basamento en el primer encendido solo en el dibujo; la altitud y la integridad de la simulación se registran tal cual. La auditoría conserva 63 cuadros nativos a 12 FPS con tiempos del simulador, sin interpolación.

## Basamento adaptable y suelo terrestre

La forma y el contraste de la losa y el canal se inspiran solo visualmente en [Launch Complex 39B de NASA](https://www.nasa.gov/reference/launch-complex-39b/). El hormigón, juntas, sombras y pintura son dibujo procedural propio con [CanvasItem de Godot](https://docs.godotengine.org/en/stable/tutorials/2d/custom_drawing_in_2d.html); no se copiaron imágenes ni dimensiones. Una textura de suelo creada una vez se mezcla dentro del perfil terrestre, no se añade terreno ni colisión y no se colorea el agua. La iluminación lateral es una decisión ilustrativa local, no una lámpara adicional en el juego.

La huella se obtiene al nacer la plataforma, proyectando los rectángulos girados de las piezas bajas a la tangente local. El ancho añade margen a cada lado, se congela con ese inicio de vuelo y no depende del zoom, la masa, el encendido o la separación de etapas; un montaje asimétrico desplaza el centro pintado. Solo cubre piezas rígidas del catálogo actual: las patas de este árbol no tienen estado plegado/desplegado. La prueba utiliza cuatro siluetas a la misma cámara y casos numéricos de pata girada, cápsula sin motor, un saliente alto y un montaje ancho fuera del encuadre.

## Deriva de humo del lanzamiento

La deriva de la variante de humo es un recurso de animación, no viento físico. Actúa en las muestras maduras; la boca luminosa y el ancla del suelo permanecen fijas en sus respectivos marcos. La inclinación cambia solo el abanico del dibujo. El banco nativo contrasta calma, dos sentidos de viento, dos inclinaciones y un control sin la capa, sin tocar tiempo, combustible o posición.
