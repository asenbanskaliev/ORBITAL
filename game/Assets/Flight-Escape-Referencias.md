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

## Variante de despegue

La filmación oficial de Artemisa II se observó solo como referencia de composición, sin importar vídeo ni fotogramas. El núcleo luminoso sigue la tobera; una capa separada dibuja hasta ocho muestras con posición y edad simulada, y cinco bultos sobre un ancla de terreno que permanece fija. Los tonos cálidos de cerca del fuego pasan a gris al cortar. Las partículas se ensanchan, suben ligeramente y se desvanecen. No hay emisión volumétrica fuera de una secuencia atmosférica que empieza cerca del suelo; las tres llamas de la prueba no se fusionan y ni el empuje ni el consumo toman datos de este dibujo. La versión anterior se conserva para el A/B nativo.

Las muestras antiguas usan el mismo sentido de giro que el aire de la simulación y se solapan para que el penacho no parezca una hilera de puntos. El ancla se conserva en el marco del terreno.
