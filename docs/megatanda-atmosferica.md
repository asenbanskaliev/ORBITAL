# Megatanda atmosférica

El simulador usa radios y atmósferas de juego escalados; no se comparan directamente altitudes reales. Se conserva el modelo actual de fuerzas y temperatura.

## Primer corte: observación y verificación
- Una pasada desde el borde o un inicio dentro del aire, diferenciados. Entrada/salida, contacto, destrucción o cambio de cuerpo.
- Ángulo inicial relativo al aire, presión dinámica máxima, desaceleración de arrastre máxima, carga térmica máxima, trabajo disipado en el marco del aire. El trabajo no equivale a calor absorbido por el escudo.
- Cabina: presión actual y pico de desaceleración por arrastre, no aceleración total. Visible con guiado, q ≥ 10 kPa o velocidad relativa al aire ≥ 250 m/s; umbrales de presentación, no límites físicos. El registro no se interrumpe en vuelo lento.
- Pruebas de entrada/salida rasante, repetición/restauración, interruptor sin arrastre y perfiles de densidad de catálogo.

## Pendientes
- Corredores con barridos de ángulo/masa/área por planeta; clasificación de aerofrenado, aerocaptura y rebote basada en órbitas inicial y final.
- Datos GRAM y otras referencias: contrastar licencias, escala, composición y unidades antes de generar tablas propias. No afirmar validación con NASA hasta ejecutar la comparación.
- Viento, ablación, mejora del paso de integración y colisiones continuas: separar propuestas y medir convergencia antes de cambiar física.
- Efectos de plasma, sonido, colores por mundo y diseño de avisos; comprobar capturas en ambos idiomas.
- Validación con jugadores: no se ha ejecutado.

## Corte de tiempo acelerado

El descenso por el radio de seguridad de rieles se resuelve con la cónica, antes del muestreo de colisiones e influencias. Para órbitas cerradas se calcula la anomalía de entrada; para abiertas se acota el tramo descendente. Así un paso atmosférico rasante de duración inferior a un intervalo de la rejilla no se salta por acelerar varias vueltas. Se conserva la búsqueda de otros eventos anteriores. El corte no sustituye la resolución continua de terreno ni certifica una trayectoria de entrada.
