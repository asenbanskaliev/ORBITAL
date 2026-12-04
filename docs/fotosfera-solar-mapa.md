# Fotosfera solar del mapa

El atlas es un dibujo propio offline: células convectivas claras a dos escalas y calles cálidas de intensidad desigual, oscurecimiento en el limbo y dos regiones pequeñas de manchas, con umbra y penumbra esquemáticas. Se exagera la escala de los gránulos para que se lean en un mapa; no expresa el estado observado del Sol ni una temperatura. La corona, las prominencias y la órbita no proceden del atlas.

- [Hinode, granulación en alta resolución (NASA SVS)](https://science.nasa.gov/svs/hinodes-high-resolution-view-of-solar-granulation/): organización granular.
- [SDO/HMI continuo (NASA)](https://sdo.gsfc.nasa.gov/data/): disco y manchas, no la imagen EUV. [SunPy](https://github.com/sunpy/sunpy) y [Helioviewer](https://github.com/Helioviewer-Project/python-api) sirven para inspeccionar observaciones fuera del juego, no son dependencias.
- [aiapy](https://github.com/LM-SAL/aiapy) procesa SDO/AIA; no se usa como referencia de color del continuo.
- [FastNoiseLite en Godot](https://github.com/godotengine/godot/blob/master/thirdparty/README.md) ofrece ruido celular. Aquí se eligió un generador offline pequeño de celdas perturbadas para controlar calles y manchas reproducibles sin ruido por cuadro; no incorpora código ni datos externos.

Regenerar desde la raíz con `node tools/generar-fotosfera.mjs`. La textura se importa con Godot y se reutiliza. No hay descarga en ejecución. `ORS_DIAG_MAP_SUN_LEGACY_PHOTOSPHERE=1` conserva la apariencia anterior para diagnóstico.
