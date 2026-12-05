# Panel solar fijo civil

- Pieza nueva `solar_panel_fixed` en Utilidad y en la mejora Energía solar de Carrera. No cambia ninguna pieza ni identificador existente; en el modo libre la pieza queda en el catálogo normal.
- Panel fijo de 2×1 y 0,2 t, 2 unidades por segundo nominales de juego. La ficha de la paleta lo explica; la telemetría de vuelo distingue estado de luz, desconexión, falta de batería, batería llena y modo sin recarga. Una conexión es continuidad geométrica por el grafo existente desde el primero de los mandos unidos; no modela cableado real.
- La sombra usa el disco del cuerpo local. No incluye penumbra, terreno, eclipses entre cuerpos, actitud del panel ni oclusión por otras piezas. No integra recarga durante saltos de tiempo sobre rieles, reposo sin rodadura ni amerizaje. Son las rutas históricas de energía, que no cambian para sonda ni cápsula.
- No hay botón de despliegue. El plegado, persistencia de esa maniobra y recarga orbital durante saltos largos son cortes posteriores. El panel fijo no necesita campos nuevos; la carga continúa en la batería y se recalcula la luz al volver.
- El SVG compartido entre editor y vuelo es original; ningún dato pretende reproducir hardware real.

La licencia de Carrera ya comprada desbloquea el panel al volver a abrirla, sin cobro. La recompensa base por misión sigue en 198 créditos.
