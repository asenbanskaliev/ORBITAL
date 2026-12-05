# Cielo de vuelo y descenso

En el fondo de la cámara de vuelo, el lado iluminado se calcula respecto a la vertical local y a la posición del Sol del **juego**. La densidad permite que se desvanezca en altura; el horizonte distingue día, ocaso y noche. La bruma se mueve con el reloj de simulación, no con el reloj del ordenador. No se dibuja un destello de lente permanente. El vacío conserva las estrellas fijas. Es una interpretación visual, no un modelo de dispersión atmosférica calibrado.

No se tocan la física, el calentamiento, la nave, el agua, el terreno, la cabina ni la Carta Sistema. El banco ensaya escenas preparadas, no certifica por sí solo un descenso jugado ni una misión.

El ensayo nativo usa la misma exportación en 720p ES y 1080p EN. Comprueba día, ocaso a ambos lados, noche, capas con el reloj, pausa idéntica, atenuación superior y vacío/Luna idénticos al anterior. Conserva A/B y mide p95 A/B/B/A sin lectura de imágenes en el tramo de rendimiento. La variable de diagnóstico `ORS_DIAG_FLIGHT_SKY_OFF=1` restaura el tinte anterior.
