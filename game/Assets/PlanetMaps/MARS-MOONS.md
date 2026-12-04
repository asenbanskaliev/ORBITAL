# Retratos de alcance cercano: Fobos y Deimos

Los retratos incorporan **formas observadas** y un material rocoso propio.
Están horneados y no cambian de orientación o iluminación durante el juego.
No son terrenos de aterrizaje, mapas de albedo medido ni una recreación exacta del relieve fino.

| Archivo | Origen de la forma | Rejilla planetocéntrica |
|---|---|---|
| `phobos-portrait.png` | `data/m1phobos.tab`, SHA-256 `e19d7f585d710747fa4350c078c558003a7e2122162e908d5fdd33b1970f0b1b` | radios de 2° |
| `deimos-portrait.png` | `data/m2deimos.tab`, SHA-256 `9a4dbc132c7546acb2ef26a386d306f155519f0988c8052acb2276ddeb7ca2fd` | radios de 5° |

Fuente: [PDS Small Body Optical Shape Models v2.1](https://sbn.psi.edu/pds/resource/oshape.html), archivo público [EAR-A-5-DDR-SHAPE-MODELS-V2.1](https://sbnarchive.psi.edu/pds3/non_mission/EAR_A_5_DDR_SHAPE_MODELS_V2_1.zip). Crédito: Peter C. Thomas y NASA Planetary Data System; documentación del modelo, Thomas (1993). [La ficha del portal NASA identifica el conjunto como de dominio público estadounidense](https://data.nasa.gov/dataset/small-body-shape-models-v2-1-6b98a); no se incluyen los mosaicos FITS, la malla de visualización JPL ni elementos con identidad de NASA.

Referencias de aspecto, no incorporadas: [Fobos, NASA/JPL-Caltech](https://science.nasa.gov/resource/phobos-mars-moon-3d-model/), [Deimos, NASA/JPL-Caltech](https://science.nasa.gov/resource/deimos-mars-moon-3d-model/), [Stickney, USGS/IAU](https://planetarynames.wr.usgs.gov/Feature/5707) y [NASA/JPL: uso de imágenes](https://www.jpl.nasa.gov/jpl-image-use-policy/).

Para regenerar fuera del juego con Python, NumPy, Pillow y SciPy:

```sh
python tools/visual/bake-mars-moons.py /ruta/EAR_A_5_DDR_SHAPE_MODELS_V2_1.zip game/Assets/PlanetMaps
```

El horneado suaviza la interpolación de radios, proyecta la primera intersección ortográfica y aplica luz y material mate. El alfa queda dentro del disco nominal con margen adicional de dibujo. Por debajo de 34 píxeles de radio se conserva el símbolo original, sin carga de textura. Se reutiliza un retrato por cuerpo en el renderer. No cambian nombres, tamaños de selección, órbitas, radios, gravedad ni colisiones.
