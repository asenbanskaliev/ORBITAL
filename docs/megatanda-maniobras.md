# Megatanda de maniobras orbitales

## Primer corte: ventanas y captura
Se corrigen el sentido de la fase de encuentro, la inversión de velocidad al llegar a una órbita de giro contrario y el instante de salida de la elipse dibujada. La captura ligeramente tardía resta también la velocidad radial. Los casos circulares se contrastan con integración RK4 independiente de la propagación Kepler, comprobando posición, velocidad, energía y momento angular.

La transferencia de Hohmann sigue siendo una aproximación coplanar circular. En órbitas excéntricas no promete interceptar el destino. El núcleo sigue siendo 2D (no se añade componente normal ficticia).

## Pendientes de implementación y evidencia
- Contabilidad de impulso realmente integrado en quemados finitos, motivos de aborto y presupuesto.
- Lambert con tiempos arbitrarios, contraste externo ESA/GMAT, ventanas por malla de fechas; no confundir Hohmann con Lambert.
- Transferencia bielíptica y correcciones de encuentro, dispersión de ejecución y límites de cónicas.
- Acoplamiento por puerto, velocidad de cierre y maniobras de fase; tutores y validación visual/humana.
- No se cambia el integrador general ni se añaden dependencias del juego.
