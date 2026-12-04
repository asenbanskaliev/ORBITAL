# Gigantes: atmósferas, no terreno

Los cuatro WebP son arte procedural original de ORBITAL: ningún píxel de NASA, ESA, imágenes de terceros o juegos de referencia se incluye. `generar.py` parte de bandas latitudinales, ondas periódicas deterministas, ruido de deformación y vórtices desenrollados alrededor de un eje. Las bibliotecas Python son solo herramientas opcionales de autoría; el juego carga cuatro texturas 1024×512 en Godot 4.7.2/.NET 8 GL Compatibility. El shader solo aplica iluminación, orientación ilustrativa y bruma dentro del disco: no hay relieve sólido, casquetes de terreno ni nueva superficie física. Los mapas tabulan nubes en coordenadas 2:1, no son fotos observacionales.

| Cuerpo | Referencia primaria y crédito | Qué se transmite; límites de la referencia |
|---|---|---|
| Júpiter | [Cassini PIA07782, NASA/JPL/Space Science Institute](https://www.jpl.nasa.gov/images/pia07782-cassinis-best-maps-of-jupiter-cylindrical-map/), [retrato PIA04866, NASA/JPL/Space Science Institute](https://science.nasa.gov/resource/cassini-jupiter-portrait/) | PIA07782 es mapa global cilíndrico (360°×180°, planetocéntrico), no un disco; remuestreo con cuidado de seam y polos. El retrato no sirve de UV. Bandas ocres/crema, bordes ondulados y vórtice rojizo austral. Juno a color realzado no es una muestra cromática literal; [PIA21775](https://www.jpl.nasa.gov/images/pia21775-jupiters-great-red-spot-in-true-color/) lleva condición CC-NC-SA y crédito Björn Jónsson + datos Juno, no se usa el contenido. |
| Saturno | [Cassini PIA12567, NASA/JPL-Caltech/Space Science Institute](https://science.nasa.gov/resource/saturn-planet-six/); [Hubble en visible, créditos de la ficha](https://science.nasa.gov/asset/webb/saturn-wfc3-uvis/); [USGS ring nomenclature](https://planetarynames.wr.usgs.gov/Page/Rings?rings=saturn) | Bandas crema y trigo menos contrastadas que Júpiter. Los anillos con división Cassini son un plano, no una textura del globo ni un segundo radio físico. PIA12567 es un disco natural, no un mapa global. Alternativa [Webb NIRCam NASA/ESA/CSA et al., procesamiento Joseph DePasquale STScI](https://science.nasa.gov/asset/webb/saturn-nircam/) para estructura, no paleta visible. |
| Urano | [Oxford, Patrick Irwin y equipo: reproceso de Voyager 2](https://www.ox.ac.uk/news/2024-01-05-new-images-reveal-what-neptune-and-uranus-really-look-0); [ESA/Webb weic2310a](https://esawebb.org/images/weic2310a/), crédito en ficha NASA, ESA, CSA, STScI y colaboradores; [NASA Uranus Facts](https://science.nasa.gov/Uranus/facts/) | Verde azulado suave, bruma polar estacional, bandas débiles y orientación de eje distinta. Inclinación física 97,77° no es la inclinación proyectada constante del retrato. Anillos finos y discretos, no adoptar el brillo NIR de Webb como magnitud visible. |
| Neptuno | [Irwin et al., OUP MNRAS y ficha CC BY 4.0 en Oxford ORA](https://ora.ox.ac.uk/objects/uuid%3Abd2a8681-ef1a-4e90-a13f-8d4a69f6b8a6); [Webb NIRCam, NASA/ESA/CSA/STScI y Joseph DePasquale/Naomi Rowe-Gurney](https://science.nasa.gov/asset/webb/neptune-wide-field-nircam/); [USGS arcos](https://planetarynames.wr.usgs.gov/Page/Rings) | Azul verdoso levemente más azul que Urano, no cobalto artificialmente realzado. Las nubes altas y las tormentas son contrastes localizados, no continentes; la mancha es ilustrativa, no perpetua. Anillos tenues y arcos asimétricos de Adams se estudiarían fuera de esta máscara, no en la textura de nubes. |

## Condiciones de uso de la documentación

- [Normas NASA](https://www.nasa.gov/nasa-brand-center/images-and-media/) y [JPL Image Use Policy](https://www.jpl.nasa.gov/jpl-image-use-policy/): verificar cada ficha, aviso de terceros, atribución, modificaciones y no implicar patrocinio. PIA07782 / PIA12567 tienen los créditos arriba y su procedencia pública; en este corte **solo se consultan**.
- [ESA/Webb CC BY 4.0](https://esawebb.org/copyright/) con crédito específico y salvedades. NIR es fuente morfológica, no color verdadero. Los [mapas equirectangulares Solar System Scope de INOVE](https://extension.solarsystemscope.com/textures/) se distribuyen CC BY 4.0 con atribución/cambios; útil como plan B, no importado y revisar paletas contra Irwin. No aplicar la licencia de un repositorio a sus imágenes en bloque.
- [FastNoiseLite](https://github.com/Auburn/FastNoiseLite), MIT; la [versión vendida por Godot 4.7.2](https://github.com/godotengine/godot/blob/4.7.2-stable/thirdparty/README.md) es 1.1.0, Git f7af54b56518. Upstream 1.1.1 es otra opción de generación CPU, no una dependencia añadida. El generador de este corte usa ondas propias y no difunde código de terceros.
- [Godot 4.7 Compatibility](https://docs.godotengine.org/en/4.7/engine_details/architecture/internal_rendering_architecture.html) y [material espacial](https://docs.godotengine.org/en/4.7/tutorials/shaders/shader_reference/spatial_shader.html): proyección/iluminación analítica y caché del renderer existente. Evitar niebla volumétrica, compute shaders y reflejos Forward+.

## Anillos y sombra: siguiente corte, no incluidos

Mantener el anillo simple existente del mapa del sistema. Para una vista cercana usar dos mitades de una misma corona elíptica continua, girada con el eje visual, y un perfil radial propio premultiplicado. Parametrizar un radio r y ángulo θ de anillo, proyectar (x=r\cos θ, y=r\sin θ\cos i, z=r\sin θ\sin i), con i=0 visto de frente y z positivo hacia cámara; dibujar mitad z<0, disco con máscara, mitad z≥0. Si se requiere precisión para un anillo casi frontal con alguna superposición, usar prueba de profundidad del disco a ese píxel antes de componer. Mantener el plano geométrico estable; modular solo ruido/polvo leve por textura, no convertirlo en partículas físicas. Si de canto, aplicar un mínimo óptico opcional suave para evitar batido de subpíxel, no ensanchar el hitbox. Sombra de planeta sobre corona por intersección del rayo hacia el Sol con esfera; sombra de corona sobre planeta por intersección del rayo local con el plano de anillo y perfil de opacidad. Para mapa y selección, la corona se dibuja antes de órbitas/trayectorias, SOI, marcadores, hit-testing y rótulos: no se añade collider, relieve ni fuerza. En 720p/1080p ocultar detalle bajo umbral, conservar resultado fuera del círculo en la parte no ornamental y no invadir la trayectoria con el primer plano. Código/activos de [I, Voyager](https://github.com/ivoyager/planetarium/blob/master/IVOYAGER_ASSETS.md) y [Celestia](https://github.com/CelestiaProject/Celestia/blob/master/src/celengine/render.cpp) solo como referencias de organización, no incorporados.

## Movimiento y luz

La primera vista se hornea estática por perfil con exposición editorial. Se declaran entradas `sun_direction` (+X derecha, +Y arriba, +Z cámara), `surface_longitude` en radianes y `cloud_phase` opcional para el futuro contrato; no están conectadas aún a la física del juego. Para el siguiente corte usar vector solar proyectado y tiempo simulado, no `TIME` del shader ni ciclos de velocidad aparente arbitrarios como dato astronómico. Si se anima, usar bandas de distintas velocidades de deriva sutil, cuantizar fase y luz por buckets, respetar pausa y ocultación. Al warp alto congelar o estabilizar presentación para evitar estrobo, sin avanzar animación del software fuera del tiempo del juego.

## Candidato de luz y capas próximas
El sombreado usa la dirección del Sol del simulador, proyectada en el plano
del mapa (+X derecha, +Y arriba, Z=0). No corresponde a una vista 3D fechada
de la NASA. La longitud sigue `RotationAt` (Urano conserva el signo
retrógrado); una deformación de nubes en la capa óptica usa ritmos artísticos
independientes y sutiles, nunca viento ni meteorología física. La pausa
conserva el cuadro y por encima de ×5 se congela la fase, se desactiva el
brillo viajero de Saturno y no se acumulan tareas. Sólo se proyecta el planeta
enfocado; los iconos globales retienen la vista esquemática.

Saturno conserva la inclinación artística y los radios del juego. En
tres niveles delante de los trazos ordenamos anillo trasero, disco y
anillo delantero. Con el mismo Sol se atenúa el anillo tras el planeta y
se proyecta la sombra de las bandas en el disco. El brillo animado de la
corona es sólo una modulación óptica de su textura, no mueve su plano.
Usamos de referencia visual (no se incorporan píxeles) [Hubble OPAL
visible](https://science.nasa.gov/asset/hubble/hubbles-decade-long-views-of-the-outer-solar-system-planets/)
y [Cassini: Sol, anillos y sombra](https://science.nasa.gov/resource/crescent-at-equinox/).
