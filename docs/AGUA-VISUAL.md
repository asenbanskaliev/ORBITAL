# Agua de vuelo y amerizaje

Acabado de dibujo 2D propio. La carta solar, la cota del mar, la dinámica de
choque, la flotación y los guardados no cambian. El suelo conserva su orden
sobre el sector de agua; se compone una sola textura, crestas poco contrastadas
y, únicamente al observar una entrada física en agua, espuma, onda y gotas.

Se estudió la separación de agua y reflejo en [GDQuest Shaders](https://github.com/gdquest-demos/godot-shaders)
y la propagación local de una perturbación de
[Physical Liquids 2D](https://store.godotengine.org/asset/amradel/physical-liquids-2d/).
No se copió código, textura ni simulación externa. No se usa Crest, cómputo ni
lectura del framebuffer para dibujar el producto. Corre en Compatibility.

La luz viene del Sol del mundo jugado proyectado sobre la normal y tangente
locales. Día, ocaso y noche varían intensidad y tono sin reloj de pared. Las
ondas avanzan al transcurrir el tiempo de simulación, no al dibujar más
fotogramas. No se crea un contacto al cargar una nave ya flotando.

El banco de Windows exporta una vez y mide 720p ES y 1080p EN. Compara mar,
costa y cápsula sobre el agua con el acabado anterior; comprueba el pulso y la
pausa, el control de tierra firme y el coste de cuadro ABBA. Sus capturas son de
una escena de diagnóstico ejecutada por Godot, no una partida completa.

## Integración con el núcleo de oleaje

El candidato integrado dibuja la altura de `OceanSurface`, conserva la pose del cuerpo físico y no aplica un segundo giro o desplazamiento gráfico. El pulso de entrada terrestre usa el instante y longitud del contacto del núcleo, y su intensidad se ajusta con el pico de volumen sumergido y su tasa durante los primeros 250 ms; cargar una nave flotante no repite el golpe. La validación Windows comprueba las esquinas pintadas contra coordenadas del núcleo, una sola entrada, volumen, pausa y controles negativos. Las bolsas inflables quedan fuera de este corte.
