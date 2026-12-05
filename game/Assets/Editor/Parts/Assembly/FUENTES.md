# Proyección original de cuatro piezas del editor

Este corte renueva la cápsula pequeña, el tanque 2×4, el separador 2×1 y
el motor Hawk como un conjunto. Los perfiles de revolución salen de pares
(altura, radio) con 64 unidades por celda y cámara ortográfica lateral.
El mismo eje, luz transversal y brida visual (diámetro de 108 unidades
sobre la huella de 128) mantienen la continuidad cuando los cuatro se
montan sobre un mismo eje. Las líneas de paneles y materiales pertenecen
a cada volumen; no hay sombras pintadas sobre otras piezas.

La huella y rotación vienen del catálogo y no se cambian. Las demás piezas,
el dibujo de vuelo, las uniones físicas, el precio y el JSON de planos se
mantienen. Los SVG antiguos sirven para la comparación nativa y respaldo
del editor. El nuevo arte se recorta al SVG completo con la proporción real
de cada huella, no al cuadrado usado por algunos iconos previos.

Referencias de lenguaje visual, sin copiar imágenes, geometrías, marcas
ni reglas internas:
- [Team Curiosity, montaje público de SFS 2](https://teamcuriosity.com/Screenshot%203.webp):
  coherencia de escala y junta en una pila; [catálogo](https://teamcuriosity.com/Screenshot%205.webp)
  para diferenciar siluetas de piezas a tamaño de icono.
- [NASA, Orion Crew Module](https://www.nasa.gov/reference/crew-module/):
  cono, materiales y juntas estructurales.
- [SpaceX, Falcon 9](https://www.spacex.com/vehicles/falcon-9/fairing):
  separación visual de casco cilíndrico, interetapa y grupo de propulsión.

Desde la raíz: `node game/Assets/Editor/Parts/Assembly/generate.mjs --check`
comprueba que los SVG versionados corresponden exactamente al generador.
Con `--write` se regeneran. Node solo se usa en producción de arte y CI.

- Referencia de proceso: [CadQuery, perfiles y revolución](https://github.com/CadQuery/cadquery/blob/master/doc/examples.rst) y [demo 3D en 2D de Godot](https://godotengine.org/asset-library/asset/2804). Se usa el perfil plano equivalente exportado, no se incorpora un motor CAD ni un segundo renderer.

El tanque monta el perfil de 128×256; su icono del catálogo usa el mismo perfil con márgenes transparentes y encuadre 128×128, para mantener el alto de la fila.

## Montaje lateral

La variante añade piezas existentes: tanque 1×2 y Kolibri mantienen su tamaño,
y dos puntales 1×1 por lado conectan los módulos de huella más estrecha a la
pila central. Los puntales no son separadores. Las placas de apoyo solo se
ven cuando un puntal horizontal unido toca una cara lateral positiva del
depósito, dentro del rectángulo de la propia pieza. No tapan el hueco entre
los cuerpos ni dibujan uniones por vértice. No se ha añadido un adaptador
cónico de una celda, un separador lateral dedicado ni una vista en corte.

## Depósitos de 8 celdas

El 2×8 comparte plano Ø2 con el 2×4; el 4×8 conserva su propio ancho
Ø4. Ambos usan paneles equivalentes y una costura intermedia, sin alargar
el detalle fino. Los iconos cuadrados son encuadres transparentes de la
misma geometría. Si se montan diámetros distintos, se ve el hombro real
de las piezas; el catálogo no ofrece un adaptador cónico dedicado y aquí
no se disfraza una pieza existente de adaptador. No hay sinfín de textura,
adaptación de colisiones ni ajuste de capacidades.
