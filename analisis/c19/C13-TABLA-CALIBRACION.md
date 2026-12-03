# C-13 / D-13: tabla de calibración de atraque (no contractual)

Transcripción de pruebas existentes en `b7588d97f9a0cab51f72fad23a15d6d4a66c48b4` (#46), no una corrida nueva. La [tarjeta C-13](C19-CAMPANAS.md#c-13--acoplamiento-como-tabla-de-bordes) y [D-13 del 02/12](../DECISIONES-APROBADAS-02DIC.md#2-valores-sin-fundamento-se-fijan-por-medición-no-por-firma) permiten documentar medición, no declarar aceptación formal.

## Casos a cada lado del umbral actual

En los seis casos se usan dos naves de un solo puerto `docking_port_1x1` y cuerpos con el centro de masa de cada nave. El anfitrión está en el origen, quieto, ángulo 0; el invitado está sobre +Y con la velocidad relativa sobre ese eje. Oposición ideal de puertos: invitado a π. Para error angular θ se usa π+θ. [Fixture y llamadas a producción](https://github.com/asenbanskaliev/ORBITAL/blob/b7588d97f9a0cab51f72fad23a15d6d4a66c48b4/tests/Ors.Core.Tests/DockingThresholdCalibrationTests.cs#L264-L306).

| Magnitud (umbral actual) | Entrada probada | Controles fijos | Veredicto que exige el test | Fuente exacta |
|---|---:|---|---|---|
| Distancia (2,00 m) | 1,99 m | 0 m/s, oposición ideal | `CanDock=true`; motivo vacío; velocidad y ángulo válidos | [105–109](https://github.com/asenbanskaliev/ORBITAL/blob/b7588d97f9a0cab51f72fad23a15d6d4a66c48b4/tests/Ors.Core.Tests/DockingThresholdCalibrationTests.cs#L105-L109) |
| Distancia (2,00 m) | 2,01 m | 0 m/s, oposición ideal | `CanDock=false`; `DistanceOk=false`; motivo contiene «puertos a» | [111–114](https://github.com/asenbanskaliev/ORBITAL/blob/b7588d97f9a0cab51f72fad23a15d6d4a66c48b4/tests/Ors.Core.Tests/DockingThresholdCalibrationTests.cs#L111-L114) |
| Velocidad relativa (2,00 m/s) | 1,99 m/s | 1,00 m, oposición ideal | `CanDock=true`; motivo vacío; distancia y ángulo válidos | [179–183](https://github.com/asenbanskaliev/ORBITAL/blob/b7588d97f9a0cab51f72fad23a15d6d4a66c48b4/tests/Ors.Core.Tests/DockingThresholdCalibrationTests.cs#L179-L183) |
| Velocidad relativa (2,00 m/s) | 2,01 m/s | 1,00 m, oposición ideal | `CanDock=false`; `SpeedOk=false`; motivo contiene «velocidad relativa» | [185–188](https://github.com/asenbanskaliev/ORBITAL/blob/b7588d97f9a0cab51f72fad23a15d6d4a66c48b4/tests/Ors.Core.Tests/DockingThresholdCalibrationTests.cs#L185-L188) |
| Error angular (10,0°) | 9,9° | 1,00 m, 0 m/s | `CanDock=true`; motivo vacío; distancia y velocidad válidas | [242–247](https://github.com/asenbanskaliev/ORBITAL/blob/b7588d97f9a0cab51f72fad23a15d6d4a66c48b4/tests/Ors.Core.Tests/DockingThresholdCalibrationTests.cs#L242-L247) |
| Error angular (10,0°) | 10,1° | 1,00 m, 0 m/s | `CanDock=false`; `AngleOk=false`; motivo contiene «desalineados» | [249–253](https://github.com/asenbanskaliev/ORBITAL/blob/b7588d97f9a0cab51f72fad23a15d6d4a66c48b4/tests/Ors.Core.Tests/DockingThresholdCalibrationTests.cs#L249-L253) |

**Por qué esos órdenes de magnitud.** Geometría 1×1: contacto a 1 m; techo de 2 m con una celda de hueco ([74–99](https://github.com/asenbanskaliev/ORBITAL/blob/b7588d97f9a0cab51f72fad23a15d6d4a66c48b4/tests/Ors.Core.Tests/DockingThresholdCalibrationTests.cs#L74-L99)). Velocidad: banda entre el mayor salto de empuje de un paso en la nave seca de referencia y la menor tolerancia de choque de sus piezas ([136–173](https://github.com/asenbanskaliev/ORBITAL/blob/b7588d97f9a0cab51f72fad23a15d6d4a66c48b4/tests/Ors.Core.Tests/DockingThresholdCalibrationTests.cs#L136-L173)); aquí no se publican cifras de sus extremos, que el test calcula. Ángulo: banda entre el giro de un paso y `asin(0,5/2)` ≈ 14,48° a la distancia publicada ([205–235](https://github.com/asenbanskaliev/ORBITAL/blob/b7588d97f9a0cab51f72fad23a15d6d4a66c48b4/tests/Ors.Core.Tests/DockingThresholdCalibrationTests.cs#L205-L235)).

**Límites.** Son seis observaciones del oráculo de prueba, no seis corridas ni maniobras con UI. Los controles de rechazo fijan sus entradas; las aserciones de los otros dos indicadores se hacen explícitamente en el lado que acepta. Esta tabla no acredita de forma aislada igualdad exacta, signo opuesto del error angular, combinaciones de bordes, ni una corrida nueva del SHA. Los extremos que calculan las pruebas son independientes de estas seis filas. El multiplicador operativo es ±1 % sobre cada umbral, tal como lo usan los tres tests; no se cambia ningún literal.

## Índice de TODO 734: qué queda por firmar

Resumen de IDs y tipo de decisión, no sustituto del texto normativo. Los 39 figuran pendientes en la [tabla original §6.8](../pre19/PRE19-I.md#68-autor-y-aprobación-por-criterio-congelado-inventariomd21); los bloques de firma son los del [plan A-1…A-7](../PLAN-DECISIONES.md).

| Bloque | Ciclo | Identificadores originales | Filas | Tipo |
|---|---|---|---:|---|
| A-1 | Común | 6.1-1…6.1-8 | 8 | Evidencia, defectos, registro de corridas y revisión independiente |
| A-2 | C19 | 6.2-1…6.2-5 | 5 | Física, tolerancias, oráculo, exclusiones y reutilización de C14 |
| A-3 | C20 | 6.3-1…6.3-5 | 5 | Rendimiento, comparabilidad y repetición |
| A-4 | C21 | 6.4-1…6.4-5 | 5 | Aislamiento, duración, durabilidad y memoria |
| A-5 | C22 | 6.5-1…6.5-4 | 4 | Misiones obligatorias, ventana y protocolo por caso |
| A-6 | C23 | 6.6-1…6.6-5 + 6.6.1-1 | 6 | Medición visual, alcance, exclusividad y foco/teclado |
| A-7 | C24 | 6.7-1…6.7-6 | 6 | Distribución exacta, inventario, regresión, excepciones y reapertura por SHA |

Publicar la calibración no congela el contrato C-13, no firma ninguna fila de TODO 734 y no declara PASS. No se retocan parámetros ni criterios.
