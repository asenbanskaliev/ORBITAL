# Comparación de latencia de fotogramas del editor

## Hipótesis y aislamiento

La comparación de microoperaciones del núcleo no demuestra el rendimiento del
juego exportado. Aquí se repite una sola escena: el editor con nave de catálogo
de `--fps-escenario=editor`, procedente del banco #412. Se exporta dos veces la
misma revisión de #460 (`9900c08b`), en worktrees separados y en un solo agente
Windows. No cambia el runtime por defecto, no se incorporan dependencias y no
se publican binarios. Los SDK de compilación siguen el banco de #460 (9.0.321
para control y 11.0.100 para candidato): se comparan exportaciones completas,
no se atribuye toda diferencia exclusivamente al JIT.

## Protocolo reproducible

`pwsh -File tools/MeasureEditorRuntime.ps1` con los prerrequisitos descritos
en el workflow dedicado. Antes de medir, cada ejecutable acredita su runtime
real con el menú y metadatos de exportación. Luego se ejecutan cuatro procesos
en orden 8/11/11/8, perfil nuevo por bloque, misma resolución, compatibilidad
GL, sin audio físico y con VSync consultado como desactivado antes y después
de cada ventana. Se descartan 2 s de calentamiento y se miden 20 s por proceso.

Se leen el mínimo y el p99 del `FrameTimeCounter` y se convierten a duración
con `1000 / fps`, respectivamente: peor fotograma y p99 de **intervalos en
ms**. No se convierte el FPS promedio en una latencia. El reloj de pared
observa intervalos entre señales ProcessFrame, no tiempos de GPU ni la
presentación en monitor. Se conserva el redondeo de la tasa ya publicada por
el banco. Se exigen 100 cuadros solo para que la cola de 1 % sea interpretable;
no es un umbral de rendimiento. El dato de VSync informado por Godot no
garantiza que el controlador no imponga un límite.

## Estado

Tabla antes/después pendiente de la ejecución nativa. El éxito del workflow
solo acredita cuatro ventanas válidas; no certifica el margen del 2 % ni
traslada el resultado a otros equipos, escenas, arranque o guardados.
No fusionar por este banco aislado.


### Primera ejecución y control del viewport

La [primera ejecución Windows](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47634284652)
exportó ambos runtimes y produjo el bloque 1 (.NET 8): 20,005 s, 1665
cuadros, viewport efectivo de 1028×720 y VSync desactivado antes y
después de la ventana. El parser esperaba 1280×720 (tamaño solicitado),
por lo que abortó sin tabla ABBA. No hubo comparación de runtimes.

El banco sigue solicitando 1280×720, pero ahora acepta solo cuatro
ventanas con **el mismo tamaño efectivo de viewport** en ambos ejes, y
como mínimo 960×540. Ese mínimo delimita qué área resulta útil para el
banco; no certifica una prueba a 1280×720. Ambas dimensiones se guardan
en el CSV. Si cambian entre bloques, el banco falla y conserva las trazas
sin emitir una tabla comparable. No se admite `NO_MEDIDO`, un marcador
duplicado, una ventana corta ni VSync activo durante la medición. El
parser comprueba esos controles con la traza real del primer bloque y
variantes negativas antes de exportar. Para reproducir solo esa prueba:
`pwsh -File tools/MeasureEditorRuntime.ps1 -ParserOnly`.
