# Referencias visuales del terreno de despegue

Este pase de ORBITAL dibuja pradera baja y claros de tierra compactada, con
grava agrupada y sombras suaves. Usa una textura propia calculada una sola vez
(768 × 320), con máscaras anchas, medianas y de detalle. La franja pisada deja
tierra visible junto a la instalación. Dos siluetas de pradera a distinta
distancia tienen menos contraste y se desplazan menos que el terreno cercano.
No cambia la altura de contacto, estructura de la plataforma, cielo, HUD,
humo ni movimiento de ningún cuerpo.

| Referencia | Qué se tomó como idea |
| --- | --- |
| [Grass Path 2, Poly Haven](https://polyhaven.com/a/grass_path_2) | Límites irregulares entre hierba, grava y tierra; sin incorporar imágenes. |
| [Dirt, Poly Haven](https://polyhaven.com/a/dirt) | Variación de densidad y dirección del detalle; sin incorporar imágenes. |
| [FastNoiseLite, Godot](https://docs.godotengine.org/en/stable/classes/class_fastnoiselite.html) | Separar escalas de ruido; la implementación es propia y no añade dependencias. |
| [Textura procedural, demo oficial de Godot](https://godotengine.org/asset-library/asset/2749) | Contraste por capas, sin usar el paquete ni mapas PBR. |

El vector de luz parte de la misma estrella y tiempo de simulación que el
cielo: posición de la estrella menos posición del planeta, proyectada en el
plano radial/tangente. De noche queda la sombra de contacto, sin simular una
sombra solar larga. La luz cálida tenue sólo colorea la losa mientras hay
llama visible cerca; se apaga al cortar y no sigue a la nube.

La comparación pasa por la misma escena, cámara y plano; alterna las capas
sin tocar posición, velocidad, tiempo, combustible ni huella de rampa. La
prueba comprueba que la dirección solar proyectada se invierte al evaluar el
radial opuesto.
