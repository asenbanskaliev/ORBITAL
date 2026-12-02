# ORBITAL: contraste de evidencias de la fase 1

Corte: 2 de diciembre de 2026. Esto actualiza la lectura de la
[auditoría histórica de las 29 tareas](../analisis/AUDITORIA-29-TAREAS.md);
no sustituye la revisión independiente de un ciclo ni registra un PASS nuevo.

## Evidencia actual en GitHub

- [Núcleo, SHA 35ccbea](https://github.com/asenbanskaliev/ORBITAL/actions/runs/46964298446):
  1.289 pruebas en .NET 11, sin fallos ni omisiones.
- [Juego y exportación, mismo SHA](https://github.com/asenbanskaliev/ORBITAL/actions/runs/46964298250):
  31 comprobaciones de escena, HUD con ventana, exportación x64 con .NET 11.0.0
  y `MENUTEST OK` en el ejecutable producido. El informe de instrumentación
  no sustituye una campaña calificante de vuelo.
- [Menú de Godot 4.7.2 con ventana](https://github.com/asenbanskaliev/ORBITAL/actions/runs/46954149551):
  tres arranques normales y un autotest. Sin cierre inesperado en el runner.
  No reproduce el incidente en el equipo afectado ni lo declara corregido.

## Contraste por ciclo

| Bloque | Evidencia corroborada | Lo que aún no acredita |
| --- | --- | --- |
| C01–C18 | [C18-ter](../analisis/C18TER-VALIDACION.md) emitió «Aprobado con reservas» sobre 6d3e190: 1.174 pruebas, 155 suites y 28 comprobaciones de escena. El CI reciente actualiza los resultados de su propia ejecución. | No trasladar aprobaciones, profundidad de mutación ni número de suites históricas al SHA nuevo. |
| PRE19 | [Inventario y criterios](../analisis/pre19/PRE19-I.md) y revisiones independientes existentes. | La firma de los 39 criterios sigue abierta en TODO 734; no es una ejecución de pruebas. |
| C19 | [Cuarta revisión](../analisis/c19/C19-R4.md) publicada. El [encabezado actual](../analisis/c19/C19-CAMPANAS.md) ya distingue las 18 campañas auditadas de la decimonovena y [las filas C16](../analisis/PRUEBAS-DIENTES-C16.md) explican por qué conservan la cita completa. | El dictamen histórico fue «No cierra». Debe revisarse la evidencia posterior y aprobarse el criterio antes de calificar. |
| C20 | [Medición inicial](../analisis/c20/C20-B-MEDICION.md) y [protocolo](../analisis/c20/C20-PROTOCOLO.md) existentes. | La medición calificante de 60 FPS sigue sin resultado; TODO 729 exige cinco corridas por escenario, ventana exclusiva y condiciones fijadas. |
| C21 | [Repetición B3](../analisis/c21/C21-B3-EJECUCION.md): ambos escritores conservaron sus escrituras, pero C2 no conservó la generación previa en 20 de 20 rondas. | No cerrar preservación de respaldo futuro (739), alcance multiarchivo (740) ni equivaler instrumentación de CI con vuelo medido. |
| C22 | [Revisión independiente](../analisis/c22/C22-R-REVISION.md) existente y [N12 corregido y reproducido independientemente](../analisis/c22/C22-N12-REPRODUCCION.md). | El dictamen sigue «No cierra»; el límite con partidas v5, los recorridos integrados y los casos ejecutables se conservan en 737 y 742. |
| C23 | [Medición visual](../analisis/c23/C23-B-EJECUCION.md) documentada en dos resoluciones, con criterios no medidos. | Falta evidencia visual y validación humana o excepción expresa. Las pruebas del menú y del HUD no la sustituyen. |
| C24 | [Exportación limpia histórica](../analisis/c24/C24-B-ENTORNO-LIMPIO.md) y [regresión histórica](../analisis/c24/C24-C-REGRESION.md) existen. El pipeline reciente además abre el menú del binario con .NET 11. | No traslada al nuevo binario las 19 comparaciones históricas; quedan guardado/carga y recorrido de distribución, avisos de terceros y reserva 730. No es una release. |

Fuente de trabajo pendiente: [TODO.md](../TODO.md), ítems **729, 730, 734,
737, 739, 740 y 742** en el corte inspeccionado. Un verde de CI, una revisión
con reservas y la aprobación del propietario son evidencias distintas.
