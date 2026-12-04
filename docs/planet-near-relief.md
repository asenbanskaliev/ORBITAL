# Detalle cercano de tierra y relieve

Este borrador amplía el sombreado local de Tierra y Luna de #198, sobre el paralaje validado de #210. Toma de [TerraBrush](https://godotengine.org/asset-library/asset/2700) únicamente la idea de adaptar el detalle a la distancia y mezclar material por la forma del terreno. No incorpora código, complementos, alturas ni texturas de terceros.

- Tierra: un tono más claro junto al lado seco de la costa se mezcla con la pendiente y los cambios de pendiente del terreno real. No cambia el mar ni añade espuma.
- Luna: se conserva la luz base de las franjas; pendiente y curvatura refuerzan la luz y la sombra en las facetas existentes. No añade nubes, halo, cráteres ficticios ni nuevos obstáculos.
- Cerca: duplica a lo sumo las paradas de tono dentro de las mismas franjas, no sus bordes ni lotes. La escala proyectada gobierna un fundido suave. Lejos: conserva exactamente las franjas anteriores, con el mismo coste de paradas. No se toca la vista orbital, altura física, colisiones, simulación ni guardados.
- Diagnóstico reversible: arrancar con `ORS_DIAG_PLANET_RELIEF_OFF=1` recupera el acabado local anterior sin desactivar el paralaje de #210.

La prueba Windows compara cuatro pares de capturas nativas del mismo ejecutable a 720p (Tierra/Luna a 1.400 y 5.200 m, zoom 0,40). Exige que no cambien silueta, cielo, estado físico ni lotes; lejos no cambia ningún píxel ni hay paradas extra. Cerca exige contraste visible sin salirse de la franja. Un segundo proceso con perfil desechable y el diagnóstico activo debe reproducir exactamente los PNG de referencia cercanos. Los tiempos se refieren al envío de dibujo CPU, no a GPU ni al hardware del jugador. Son encuadres reproducibles, no un vuelo de principio a fin.
