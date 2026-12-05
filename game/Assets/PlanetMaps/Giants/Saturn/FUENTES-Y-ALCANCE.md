# Saturno: oclusión en el mapa cercano

Tres capas originales generadas por `generar_anillos.py` (autoría Python / NumPy / Pillow), carga solo cuando el disco de Saturno ya tiene volumen, no hay animación en este corte. El plano ecuatorial relativo al retrato es estable, ancho de corona 1,2–2,3 radios del juego. La inclinación compartida con la muestra de nubes es encuadre visual, no efeméride ni cambio de órbita. Las sombras son ilustrativas calculadas con la dirección de luz estática compartida con el shader; no se presenta un eclipse real ni se modelan daños. El perfil radial propio suaviza la División de Cassini sin reutilizar mapas, y las capas contienen color propio sin píxeles de ningún tercero.

- Geometría de referencia: [NASA/JPL-Caltech/Space Science Institute, PIA12567](https://science.nasa.gov/resource/saturn-planet-six/) y [USGS, nomenclatura y radios medidos](https://planetarynames.wr.usgs.gov/Page/Rings?rings=saturn). Los valores de densidad/brillo de la tabla del generador no son mediciones.
- Comparación técnica de capas: [Celestia](https://github.com/CelestiaProject/Celestia/blob/master/src/celengine/render.cpp) y [I, Voyager](https://github.com/ivoyager/planetarium/blob/master/IVOYAGER_ASSETS.md); no se copiaron ni código ni texturas.
- Reloj futuro: alimentar la modulación azimutal mediante fase válida de simulación estable, no modificar los radios, el eje ni la sombra por el movimiento de polvo. No conectar animación a reloj de pared. No cambiar este plano ni fingir fase real con el nuevo contrato de luz hasta que soporte el mapa cercano.
- Vista sistema conserva su anillo esquemático. Apagar el efecto o no disponer de los tres recursos elimina el conjunto completo; desactivar el volumen conserva el disco original sin corona cercana. Órbitas, nave, etiquetas y puntero conservan prioridad.

## Luz de las bandas

La profundidad visual incorpora una dispersión ilustrativa dependiente de la
densidad de cada banda y del lado iluminado. En la sombra que proyecta el planeta
queda luz indirecta más neutra. Solo se hornea el color de las dos capas de
anillos: las máscaras alfa, la textura de la sombra sobre el disco, la cantidad
de capas y la luz fija del retrato no cambian. Esto no es una simulación dinámica
ni representa densidades físicas medidas. [Archivo de Cassini de PDS Ring-Moon
Systems](https://pds-rings.seti.org/) como referencia; no se redistribuyen píxeles
ni código externos.
