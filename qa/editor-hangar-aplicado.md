# Hangar Atlas, candidato del editor

Efecto 2,5D original: paneles laterales de acero, un foco cenital suave, suelo con líneas de fuga y sombras vectoriales. La referencia pública [Abandoned Spaceship](https://github.com/perfoon/Abandoned-Spaceship-Godot-Demo) solo informa la jerarquía lumínica; no se incorporan archivos, escenas, código ni dependencias de terceros.

Una textura opaca importada por Godot Compatibility sustituye el fondo plano, como una orden de dibujo. En ventanas menores de 1120×630 o fuera de proporción panorámica 1,60–2,00, o si no se puede cargar el arte, el fondo anterior se conserva. No se toca la cuadrícula, la lógica de selección/compra, el guardado, las físicas ni los controles del vuelo.

La auditoría Windows exporta el mismo candidato utilizado para la partida e inicia perfiles aislados en 1280×720 ES y 1920×1080 EN. La comparación desactiva el arte solo en el recorrido de prueba explícito para medir el mismo editor con el fondo anterior. El circuito comprueba que a 960×540 ambas variantes generan el mismo raster y que al restaurar la ventana vuelve el fondo correcto. Las tramas se miden en el runner; una ejecución sin GPU física no acredita el rendimiento en todos los equipos.
