# Módulo central de tres velas

Prototipo del videojuego, separado del catálogo y la economía. Se monta en
el morro de una sola cápsula, sin soporte lateral. Cada vela pertenece al
módulo triple; el paquete estándar sigue dibujando una sola.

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
