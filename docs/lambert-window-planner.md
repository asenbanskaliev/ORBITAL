# Lambert y malla de ventanas

Solución propia de variables universales (rama plana sin revoluciones adicionales).
Se normalizan las unidades y se acota la raíz mediante bisección. La dirección
selecciona el arco corto o largo. Las geometrías colineales y casos fuera del
intervalo se rechazan explícitamente; el caso circular de 180° dispone de
Hohmann en el planificador existente.

La malla devuelve fechas, coste de salida y llegada y motivo de rechazo.
Máximo 32 × 32 celdas por consulta. Todavía no hay interfaz de colores ni
selección por ratón. El coste es impulsivo en un solo cuerpo central, no incluye
salida de esfera de influencia, pérdidas de quemado finito ni captura planetaria.

Validación prevista: arcos circulares analíticos, reconstrucción de elipses,
repetición de malla y entradas inválidas. No se afirma contraste con pykep,
GMAT ni datos de misión hasta ejecutar un ensayo externo.
