# Escape visual de ORBITAL

El efecto anterior era demasiado tenue y corto: la misma máscara y una caída suave desde la boca ocultaban casi toda la llama a potencia media. Esta revisión añade un núcleo visible y un halo decreciente. Con aire queda más estrecho y cálido; en órbita más ancho y difuso, sin una nube de humo. Son decisiones de ilustración, no un modelo de combustión, un motor real ni un cambio de rendimiento en el juego.

- [Demo 2D oficial de Godot](https://github.com/godotengine/godot-demo-projects/tree/master/2d/particles): separación entre núcleo y partículas, tomada solo como referencia (la demo no usa nuestro modo Compatibility).
- [Stylized 2D VFX Lite](https://godotengine.org/asset-library/asset/5564): ejemplos de composición de capas; no se descarga, copia ni importa un paquete estilizado.
- [CanvasItem de Godot](https://docs.godotengine.org/en/stable/tutorials/shaders/shader_reference/canvas_item_shader.html): base de dibujo de Godot 2D.
- [Foto del lanzamiento de Artemis I](https://www.nasa.gov/image-article/two-years-ago-artemis-i-liftoff/): contraste entre la parte luminosa y el borde difuso, solo referencia estética para la escena con aire.

Dos texturas generadas una sola vez por instancia del renderizador, un dibujo por motor activo y variación suave ligada al reloj del simulador. Se conserva el control anterior exclusivamente para A/B nativo. No se usa bloom global, humo de plataforma en órbita ni partículas de GPU. Los bancos comparan empuje medio y alto, corte, giro y separación del montaje en Windows. No cubren despegue real, humo de plataforma, todos los motores, ajustes de rendimiento de toda la escena ni validación física aeroespacial.
