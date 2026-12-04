# Paralaje de vuelo local: Tierra y Luna

Estudio reversible: sólo se añade a una copia temporal para ejecutar la prueba. No se aplica al juego ni altera la vista orbital o el mapa.

- **Tierra:** dos capas bajas de nubes/lejanía con bordes difuminados. Responden al ángulo del marco de vuelo, con coeficientes .22 y .38. No dependen del reloj.
- **Luna:** no añadimos atmósfera, nubes, halo ni estrellas móviles. Las facetas internas responden al desplazamiento con coeficiente .76. No se toca el contorno físico.
- **Estrellas:** conservan su fondo actual, sin deriva. La variante sin activar conserva el dibujo existente.
- **Costa:** espuma breve y discontinua sólo del lado húmedo de un cruce real. El océano abierto conserva el realce largo existente y la Luna queda idéntica en la prueba aislada de espuma. Referencia de intención: [Foamy Ocean, ficha oficial](https://godotengine.org/asset-library/asset/338). No se descarga, instala ni copia ese recurso; tampoco se usa lectura de pantalla, refracción o profundidad del framebuffer.
- **Coste:** cuatro polígonos añadidos para las dos capas terrestres; en la Luna se sustituye el dibujo de facetas de pantalla por facetas ligeras y acotadas por sector. La puerta compara la mediana de 40 mediciones del envío a Godot, no de GPU, con tope de +0,60 ms.

Inspiración técnica: [paralaje 2D de Godot](https://docs.godotengine.org/en/stable/tutorials/2d/2d_parallax.html). La cámara del juego se proyecta en doble precisión y no usa Camera2D para el paisaje. Reproducimos el principio de scroll_scale con su marco actual, sin introducir una segunda cámara ni recursos de terceros.

Evidencia: Godot Compatibility en Windows, vuelo C22, PNG nativos 1280×720. En cada cuerpo se conservan las parejas desactivado/activado donde empieza la vista y tras trasladarla lateralmente 1.100 m, y un segundo fotograma con cámara quieta (exige coincidencia exacta). Tres pares adicionales, a 520 m y zoom .75 para que la orilla ocupe píxeles suficientes, activan sólo espuma para verificar que existe en costa y no añade un píxel sobre suelo, océano abierto o Luna. No es una prueba de hardware real, clima, vuelo orbital ni física de la nave.
