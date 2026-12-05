# Cielo de vuelo y descenso

En el fondo de la cámara de vuelo, el lado iluminado se calcula respecto a la vertical local y a la posición del Sol del **juego**. La densidad permite que se desvanezca en altura; el horizonte distingue día, ocaso y noche. La bruma se mueve con el reloj de simulación, no con el reloj del ordenador. No se dibuja un destello de lente permanente. El vacío conserva las estrellas fijas. Es una interpretación visual, no un modelo de dispersión atmosférica calibrado.

No se tocan la física, el calentamiento, la nave, el agua, el terreno, la cabina ni la Carta Sistema. El banco ensaya escenas preparadas, no certifica por sí solo un descenso jugado ni una misión.

El ensayo nativo usa la misma exportación en 720p ES y 1080p EN. Comprueba día, ocaso a ambos lados, noche, capas con el reloj, pausa idéntica, atenuación superior y vacío/Luna idénticos al anterior. Conserva A/B y mide p95 A/B/B/A sin lectura de imágenes en el tramo de rendimiento. La variable de diagnóstico `ORS_DIAG_FLIGHT_SKY_OFF=1` restaura el tinte anterior.

## Estratos visuales de la Tierra

Se añaden dos bandas procedurales originales (atlas periódicos de 448 × 112 cada uno). La lejana deriva más despacio; la cercana tiene más volumen, una base en sombra y se pierde antes al subir. Se usa el mismo principio de velocidades relativas que [Godot documenta para el paralaje 2D](https://docs.godotengine.org/en/stable/tutorials/2d/2d_parallax.html), aplicado a la malla del renderizador de vuelo para mantener el orden estrellas, cielo, nubes, terreno, nave. Solo dos órdenes de textura, sin lectura de la GPU ni recreación por fotograma. La deriva sigue posición y reloj simulados, no el reloj real; no agrega viento ni modifica la atmósfera física. En la Luna, fuera de atmósfera y en Carta no hay estratos.

La escena nativa «nave-baja-cota» es un observador preparado a 18 m sobre el terreno, no una partida ni una prueba de la plataforma. Al juntar el cielo con una rama de plataforma que tenga `DrawLaunchSky`, el cielo nuevo sustituye las franjas del fondo de plataforma, no se dibujan ambas; se conservan `ObserveLaunchSite`, `DrawLaunchPlatform`, la nave, las luces y el terreno. Hacen falta imágenes del despegue y la recuperación reales después de esa unión.
