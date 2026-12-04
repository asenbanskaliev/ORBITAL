# Cartografía visual de Mercurio y Venus

| Recurso en ORBITAL | Fuente y licencia | Transformación |
|---|---|---|
| `mercury-map.jpg` | [Solar System Scope / INOVE, 2k_mercury](https://www.solarsystemscope.com/textures/download/2k_mercury.jpg), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/), fuente SHA-256 `5a5c80607f643496bac9a631e71957def35ed788895f18b678ac849c2b38e48a`. | Escala de grises, 1024 × 512 y JPEG. La textura del autor puede rellenar zonas no observadas; no es una altura medida. |
| `venus-clouds-map.jpg` | [Solar System Scope / INOVE, 2k_venus_atmosphere](https://www.solarsystemscope.com/textures/download/2k_venus_atmosphere.jpg), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/), fuente SHA-256 `225012ad4911730605c4e189ca2a3bf674fce50cc48aab4102b936b47d6991ac`. | Escala de grises, 1024 × 512 y JPEG; se recolorea al renderizar. No se distribuye mapa de radar ni se colorea como terreno. |

Fuentes archivadas y verificadas por SHA-256 con [la ficha de atribución de SolarSystem](https://github.com/TanvirAhmedArnab/SolarSystem/blob/a949159a0050484634ebaf4e5124cfd17376bc49/Docs/Legal/ThirdPartyAssets.md) y [los términos de Solar System Scope](https://www.solarsystemscope.com/textures/). No se emplea código ni implementación Unity de ese proyecto.

- **Mercurio:** se contrastó el aspecto rocoso con el [mosaico MDIS de USGS](https://astrogeology.usgs.gov/search/map/mercury_messenger_mdis_global_color_mosaic_665m) y el [DEM MESSENGER](https://science.nasa.gov/svs/first-global-topographic-model-of-mercury/). La textura realza el contraste de cráteres sin halo; el microrelieve se estima de la luminancia. No se incorpora el DEM en este cambio.
- **Venus:** [Mariner 10 / NASA](https://science.nasa.gov/photojournal/venus-from-mariner-10/) orienta los tonos crema, [Akatsuki / JAXA](https://akatsuki.isas.jaxa.jp/en/mission/spacecraft/) justifica patrones nublados moderados sin confundir el ultravioleta con el color visible. El terminador es más suave que en Mercurio y el borde cálido queda dentro del disco. No es meteorología en vivo.

Los materiales y su luz son propios de ORBITAL. Se aíslan el vector solar, la longitud de superficie y (en Venus) el desplazamiento de nubes. Esta rama no aporta cálculo de efemérides, animación ni modificación física. Ningún organismo ni autor citado patrocina este proyecto.
