# Módulo central de tres velas

Pieza candidata de catálogo del videojuego: un módulo de recuperación,
tres velas y una argolla. El editor solo permite montarlo centrado sobre el
morro de una cápsula pequeña, sin girarlo ni duplicarlo por simetría. No
sustituye el paracaídas básico ni habilita automáticamente la compra. Usa
la regla existente de precio de la categoría Utilidad, sin decidir aquí
su balance definitivo. Como pieza opcional no disminuye el premio histórico
de los vuelos de Carrera.

La ilustración propia usa tela mate de gajos, costuras punteadas, suaves
variaciones de tensión y contraluz textil. Tres haces convergen en la misma
argolla. En el contacto se aflojan, giran y caen con desfase, sin comprimir
el domo a una placa plana ni afectar el simulador.

Solo se toman observaciones visuales de los descensos civiles de NASA.
No se incluyen fotos, modelos, planos ni dimensiones de un vehículo real.

La lona se subdivide en una malla 2D compacta de 8 × 4 celdas que
ondula con el reloj de simulación. Los extremos de las cuerdas consultan
la misma malla. Se consultaron dos ejemplos públicos de métodos
([tela de puntos ligados](https://github.com/coffe789/Godot-2D-Cloth-and-Verlet-Physics-Simulator)
y [cuerda flexible](https://github.com/mphe/GDNative-Ropesim)); no se instala
ni se incorpora su código. La solución usa dibujo de Godot integrado.

Iteración de tapa baja: se tomó como inspiración visual el [compartimento
delantero de Orion](https://www.nasa.gov/missions/meet-nasas-orion-spacecraft/),
sin dimensiones ni formas copiadas. El vídeo de referencia se observó antes
del contacto y durante el colapso por separado. El banco conserva el render
de referencia del SHA 2c85caa como control A/B y enfrenta dos trayectorias
idénticas, sin tocar las fuerzas, la huella ni el área. La deformación invierte
localmente el borde de la falda y los ramales calculan una curva con holgura.

Se consideraron [Waving Cloth 3D](https://github.com/profesorshader/shader-waving-cloth),
[Waving Flag](https://godotshaders.com/shader/waving-flag/), [AeroBody3D](https://godotengine.org/asset-library/asset/2580)
y [GPU Cloth Simulation](https://godotengine.org/asset-library/asset/4853).
Se toma solo el principio de ondular vértices con fase y amplitud locales
y de fijar puntos; no se incorporan shaders 3D, compute, imágenes ni binarios.

En el montaje válido la tapa se dibuja dentro del perfil continuo de la
cápsula. La pieza sigue unida y seleccionable en su huella; no se renderiza
un segundo cuerpo ni un collar exterior. Un borrador descentrado se puede conservar y corregir, pero no volar ni
presentar como recuperación central válida. El banco compara también el contorno
cerrado contra la tapa baja anterior y verifica el punto de salida en el
morro. El paracaídas estándar no se altera.
