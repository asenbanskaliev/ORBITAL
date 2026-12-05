# Cartografía de los discos del mapa

Texturas equirectangulares optimizadas para ORBITAL. La representación, el encuadre y la luz se calculan en el juego; no se incorporó ninguna captura aportada por el usuario. Las texturas no se usan como terreno físico ni para navegación.

| Archivo | Fuente NASA | Transformación |
|---|---|---|
| `earth-surface.jpg` | [NASA Earth Observatory, Blue Marble Next Generation – julio de 2004](https://science.nasa.gov/earth/earth-observatory/blue-marble-next-generation/base-map/), [JPEG original](https://assets.science.nasa.gov/content/dam/science/esd/eo/images/bmng/bmng-base/july/world.200407.3x5400x2700.jpg). Crédito NASA Earth Observatory / Reto Stöckli, NASA GSFC. | Reescalado a 2048 × 1024 y JPEG, conservando el color. |
| `earth-detail.jpg` | [NASA Earth Observatory, Blue Marble 2002](https://science.nasa.gov/earth/earth-observatory/the-blue-marble-true-color-global-imagery-at-1km-resolution/), [capa de nubes](https://assets.science.nasa.gov/content/dam/science/esd/eo/content-feature/bluemarble/images/cloud_combined_2048.jpg). Crédito NASA GSFC / Reto Stöckli. | Máscara gris de nubes de 1536 × 768. No representa meteorología en vivo. |
| `moon-surface.jpg` | [NASA Scientific Visualization Studio, CGI Moon Kit](https://science.nasa.gov/svs/cgi-moon-kit/), LROC/WAC, [mapa de color de 2025](https://assets.science.nasa.gov/content/dam/science/cds/svs/a000000/a004700/a004720/lroc_color_2k.jpg). Crédito NASA GSFC / Ernie Wright. | JPEG de 2048 × 1024 sin metadatos de origen. |
| `moon-detail.jpg` | [NASA Scientific Visualization Studio, CGI Moon Kit](https://science.nasa.gov/svs/cgi-moon-kit/), LRO/LOLA, [mapa de elevación de 8 bits](https://assets.science.nasa.gov/content/dam/science/cds/svs/a000000/a004700/a004720/ldem_3_8bit.jpg). Crédito NASA GSFC / Ernie Wright y equipo LOLA. | JPEG monocromo de 1024 × 512; modula luz únicamente. |

Uso conforme a las [directrices de imágenes y recursos 3D de NASA](https://www.nasa.gov/nasa-brand-center/images-and-media/) y la [política de reutilización de NASA Earth Science](https://science.nasa.gov/earth/faq/). No se emplean insignias ni logotipos; el proyecto no está patrocinado ni aprobado por NASA.

La pantalla Carrera reutiliza `earth-surface.jpg` y `earth-detail.jpg` para un limbo fijo de la Tierra. La luz, la atmósfera y las estrellas se dibujan en el juego. No son una imagen meteorológica o astronómica en vivo.

## Marte

- Archivo: `mars-surface.jpg`, JPEG equirectangular de 1440 × 720, recodificado para el juego sin metadatos de origen.
- Fuente: [Mars Image Texture, NASA Science](https://science.nasa.gov/3d-resources/mars/), [JPEG original](https://assets.science.nasa.gov/content/dam/science/cds/3d/resources/image/mars/Mars.jpg), composición de Viking procesada por USGS. Crédito: NASA / Jet Propulsion Laboratory & Caltech; procesamiento de imágenes Viking, USGS.
- Uso: según las [directrices de recursos 3D de NASA](https://www.nasa.gov/nasa-brand-center/images-and-media/) y la [política de uso de imágenes JPL](https://www.jpl.nasa.gov/jpl-image-use-policy/). Sin insignias, logotipos, respaldo ni afiliación.
- El color del juego es un tratamiento artístico sobre esa cartografía, no una réplica fotométrica de un Marte real. El casquete parte de la misma textura; la luz y el borde cálido son visuales y estáticos. No se modifican atmósfera, terreno ni navegación.
