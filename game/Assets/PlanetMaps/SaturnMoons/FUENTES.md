# Mosaicos de Encélado y Dione

Datos originales: NASA/JPL-Caltech/Space Science Institute, Cassini ISS y NASA Planetary Data System. [Dataset CO-S-ISSNA/ISSWA-5-MIDR-V1.0, licencia Government Works](https://data.nasa.gov/dataset/cassini-orbiter-saturn-issna-isswa-5-midr-version-1-0-f588a). No se emplean insignias de NASA ni se implica respaldo.

| Textura | Archivo original | MD5 comprobado del original | SHA-256 WebP |
|---|---|---|---|
| Encélado | [SE_400K_0_0_SIMP.IMG](https://planetarydata.jpl.nasa.gov/img/data/cassini/cassini_orbiter/coiss_3002_v3/data/images/SE_400K_0_0_SIMP.IMG) | `62c52938228651406fdfefa1cdf2ef9c` | `2ba6f85cbb3f7d964d42e4ff7dd15d43303c29d03ed8a61b389a8d2daec9ca27` |
| Dione | [SD_1M_0_0_SIMP.IMG](https://planetarydata.jpl.nasa.gov/img/data/cassini/cassini_orbiter/coiss_3003/data/images/SD_1M_0_0_SIMP.IMG) | `2b52b9643d3483f4fa44990f96b54a51` | `1baf5a56d36983fd307ff6fa722e12c3216925f8fdc287cf9e057503450adc6d` |

Verificación contra los manifiestos [COISS_3002_V3](https://planetarydata.jpl.nasa.gov/img/data/cassini/cassini_orbiter/coiss_3002_v3_md5.txt) y [COISS_3003](https://planetarydata.jpl.nasa.gov/img/data/cassini/cassini_orbiter/coiss_3003_md5.txt). Del encabezado PDS se leen `^IMAGE`, `RECORD_BYTES`, `LINES`, `LINE_SAMPLES` y `SAMPLE_BITS=8`; se toma el raster adjunto, se reduce a 768 × 384 (Pillow 13.0.0, Lanczos) y se comprime como WebP (calidad 84, método 6). No se incluyen los rasters originales.

Mosaicos fotográficos en escala de grises, con coordenadas oeste positivas. El encuadre, la iluminación y el tintado en el juego son editoriales: las imágenes no son mapas de alturas ni valores calibrados de albedo o color. Dione se encuadra hacia su hemisferio posterior ([cartografía de referencia de NASA](https://science.nasa.gov/photojournal/map-of-dione-october-2010/)). No se añade atmósfera, halo, plumas ni relieve inventado. Este acabado es exclusivamente visual: la simulación y las órbitas se conservan.
