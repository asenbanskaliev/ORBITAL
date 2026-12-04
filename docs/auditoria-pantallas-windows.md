# Banco visual de pantallas nativas (sólo QA)

Base de juego: `f5fc0631a93710d8feb4cfac3d8b977dcd60a0a2`. El banco no cambia escenas ni UI: añade un observador de prueba al proyecto de esta rama. No integrar este punto de entrada en la distribución pública.

Windows, .NET 8 y Godot 4.7.2, una exportación. Dos ejecuciones independientes (1280×720 ES y 1920×1080 EN) con perfil temporal, sin datos del jugador. `casos.tsv` documenta escena y modo para cada PNG; el manifiesto común declara hashes de la exportación.

- Menú real y práctica desde los ejemplos disponibles en fábrica; no presupone una pantalla de práctica dedicada.
- Aviso sin guardado, ajustes, centro de carrera vacío.
- Cabina en base y ascenso físico desde la nave de ejemplo, pausa y reanudación. Los menús usan eventos de ratón de Godot; el vuelo usa sus teclas reales.
- Cabina orbital por atajo de escenario F6, no por una misión completada.
- Aviso real de guardado corrupto, implantado en el perfil QA tras volver al menú.
- No se prueba reentrada avanzada en esta rama, ni se repiten mapa/editor ya acreditados por el paquete del editor Atlas.
