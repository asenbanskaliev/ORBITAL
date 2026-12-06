# 17. Diseño visual de la rampa adaptable

[Boceto editable](launch-pad-art/launch-pad-visual-study.svg). Cuatro vistas originales: retenida, apertura, ascenso y base asimétrica al anochecer. Las notas y llamadas son de este estudio, no texto que se deba llevar a cabina. Ni los perfiles ni las distancias son planos reales ni geometría validada del juego.

## Decisiones para arte de producción

- **Contacto legible:** dos siluetas de apoyo compactas, cada una con una cara de contacto y un pivote distinguibles. No cerrar sobre una tobera ni esconder un punto de contacto detrás de un panel pintado. Dejar aire visible al retirarse los apoyos. La capa de arte debe recibir la misma pose de los apoyos que el juego usa para decidir la suelta.
- **Materiales:** hormigón mate, canto con espesor y hueco central más oscuro; juntas y pernos con menor contraste que la nave; desgaste cerca de bordes y registros, no ruido uniforme. Ni plateado naranja ni luces decorativas que compitan con el fuego.
- **Profundidad:** suelo local texturado y relieves suaves al fondo. Una sombra de contacto corta ancla cada pie; la sombra larga responde al Sol. De noche, puntos de inspección discretos en la base, no un brillo uniforme sobre todo el escenario.
- **Movimiento:** pivotes visibles y giro/repliegue legible, la nave no se desplaza antes de la suelta, humo bajo que se acumula y deriva. No trasladar la nave al dibujar, ni hacer desaparecer los brazos para evitar un cruce.
- **Adaptabilidad:** la geometría baja decide la cubierta; una pieza alta no amplía por sí sola la losa. En asimetrías, ambos apoyos se definen en el mismo marco de referencia del suelo. La rampa queda fija al despegar. El boceto no sustituye la comprobación de cruce durante el barrido.

## Qué se comprobó y qué no

Se exportó el SVG a PNG (1280 × 938) y se inspeccionó la separación entre brazos y nave en cada composición. El caso ancho se revisó para que el apoyo se dibuje desde el exterior. Se revisó el [PR visual #418](https://github.com/asenbanskaliev/ORBITAL/pull/418): su cubierta, juntas y sombra pueden orientar el aspecto; no contiene una sujeción física.

Falta probar en escenas Windows a 720p y 1080p, comparar día/anochecer y nave estrecha/ancha con la misma cámara, y grabar la secuencia completa. No se toca el motor, la física ni los archivos de guardado en este corte; **no verificado en escenas**.

```sh
python3 analisis/diseno-piezas/launch-pad-art/build.py
inkscape analisis/diseno-piezas/launch-pad-art/launch-pad-visual-study.svg --export-filename=ORBITAL-rampa-estudio.png
```
