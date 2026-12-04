# Fondo local del vuelo

El fondo responde al marco de la cámara; no se mueve por reloj ni simula viento, oleaje o materia. En Tierra se añaden capas ligeras de nubes bajas, con velocidades aparentes de .22 y .38 respecto al terreno. En Luna sólo cambian las facetas interiores (.76), sin nubes, halo ni cambio de silueta. No altera terreno, colisión, nave, atmósfera física ni mapa.

Para volver al fondo anterior en un proceso de diagnóstico, definir `ORS_DIAG_PLANET_BACKDROP_OFF=1` antes de abrir el ejecutable. No modifica la partida ni configuración. La espuma estudiada en #207 no se incluye: no pasó el mínimo de visibilidad en sus primeras capturas reales.

La CI ejecuta pruebas del núcleo y captura el ejecutable de Windows sin inyección de código en dos procesos: cámara quieta y desplazada, y vuelta atrás por diagnóstico. Conserva sólo PNG y registro, no el ejecutable. La puerta stock anterior #198 acredita 29/31 tanto antes como después: conserva por separado los fallos preexistentes `--click-test` y `--editor-test`.
