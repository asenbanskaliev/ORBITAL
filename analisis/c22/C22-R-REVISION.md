# C22-R — Revisión independiente del ciclo de misiones

## Veredicto: NO CIERRA

La corrección de N12 tiene evidencia de prueba, pero no queda acreditada la
aceptación integral de C22: faltan la matriz y recorridos integrados exigidos,
varias filas se dan por aprobadas con evidencia parcial y no se reprodujeron
los casos de mayor riesgo. Esta revisión es documental, sin ejecutar Godot ni
pruebas; no fue realizada por los autores del guion ni de la ejecución.
El propietario debe decidir el cierre después de completar y revisar esas
evidencias. El paquete exige reproducción independiente y recorridos reales
cuando corresponda (`%LOCALAPPDATA%\Temp\opencode\ORS-V3-2\ORBITAL_C19_C24_V3_2\ciclos\C22.md:8-15`).

## Objetivo y alcance

Objetivo literal: **«Revisar evidencias y resolución de defectos»**. La tarea
depende de C22-B y pide veredicto, SHA e independencia
(`%LOCALAPPDATA%\Temp\opencode\ORS-V3-2\ORBITAL_C19_C24_V3_2\plan\TAREAS.json:378-389`).
No se obtuvo SHA: la revisión tenía prohibido usar Git; queda para el propietario
vincular el candidato y sus evidencias a un identificador verificable.

## Contraste de inventario

**No son «las 36 filas del guion».** El guion contiene 13 pasos de camino,
3 desafíos, 8 checkpoints C0–C7, 9 puntos P1–P9 y 13 controles N1–N13
(`C22-GUION.md:21-35,67-71,132-141,160-170,179-193`). También describe
dos tutoriales en la lista de alcance aprobada. C22-B cuenta **36 filas
propias**: 10 pantallas + 3 desafíos + 2 tutoriales + 13 controles + 8
checkpoints (`C22-B-EJECUCION.md:43-59,68-79,83-97,110-125`). La decisión
distingue 13 pasos para E2E y 10 pantallas para la firma
(`<repo>-worktrees\ors-c22-r\analisis\PLAN-DECISIONES.md:245-247`).
Coincidir en nombres o contar filas no acredita todos los efectos ni una sesión
continua.

| Bloque del guion | Contraste con C22-B |
| --- | --- |
| Camino 1–13 | Se reagrupa en pantallas 1–10; no es correspondencia uno a uno. La construcción de cuatro piezas y lanzamiento con Enter, y el botón de regreso al menú, no quedan demostrados como secuencia continua; B admite que no simula Enter del editor ni el botón de menú (`C22-GUION.md:23-35`; `C22-B-EJECUCION.md:37-39,50-59`). |
| Desafíos 3/3 | Los tres tienen fila, pero órbita usa prueba de núcleo y otra órbita testigo, y regreso muestra la llegada desde el paso 3; eso no demuestra el recorrido completo por UI (`C22-GUION.md:67-71`; `C22-B-EJECUCION.md:68-72`). |
| Tutoriales 2/2 | Ambas filas están presentes, con evidencia de pruebas y escenas separadas, no de un recorrido integrado (`C22-B-EJECUCION.md:74-79`). |
| Checkpoints C0–C7 | Los ocho tienen fila (`C22-GUION.md:132-141`; `C22-B-EJECUCION.md:110-119`), pero C0 sólo cita el test del menú y el perfil aislado; C1 cita un diseño de 30 piezas, no las cuatro del camino; C2 cita un salto de 200 m, no verifica ausencia de escritura al pasar 1.000 m; C4 muestra rotación en memoria, no ausencia de escritura. C3 y C5–C7 tienen literales pertinentes, sin que eso pruebe un recorrido continuo. |
| Controles N1–N13 | Los 13 tienen fila (`C22-GUION.md:179-193`; `C22-B-EJECUCION.md:83-97`); no todos prueban todos los efectos, según los huecos siguientes. N12 es una medición histórica del defecto, no un PASS del comportamiento corregido. |
| P1–P9 | No forman parte del conteo de 36: P1 aparece explícito; P5 y P7 tienen evidencia relacionada; P2–P4 y P6 no están completos en los literales, P8 no demuestra reinicio con el mismo paso persistido y P9 se relaciona con N13/C7. En particular P6 exige texto y desaparición a los 5 s; B admite no imprimir el texto ni acredita duración (`C22-GUION.md:160-170`; `C22-B-EJECUCION.md:50-59,97,119`). |

## Siete requisitos pendientes de medición

C22-B declara siete `NO_MEDIDO` posteriores instrumentados, pero no conserva
una lista histórica identificada de los siete
(`C22-B-EJECUCION.md:7-10,127-130`). Sus siete filas con los literales
añadidos son identificables como **pantallas 5 y 9, N8, N12, N13, C5 y C7**:

| Filas | Evidencia posterior registrada | Límite |
| --- | --- | --- |
| Pantalla 5 | `C22TEST p5... ok=True` (`C22-B-EJECUCION.md:54`) | Entrada inyectada, no teclado físico. |
| Pantalla 9 y C5 | `C22TEST p9... pasos_disco=2... aviso_guarda=True ok=True` (`C22-B-EJECUCION.md:58,117`) | Es una misma medición reutilizada para dos filas. |
| N8 | `C22TEST n8... premio=198... ok=True`, más prueba de amerizaje (`C22-B-EJECUCION.md:92`) | El literal del pago no demuestra por sí solo ambos pasos del desafío. |
| N12 | `premio2=198... vuelve_a_cobrar=True` (`C22-B-EJECUCION.md:96`) | Mide el defecto anterior, no su corrección. |
| N13 y C7 | Literales de cierre y reapertura (`C22-B-EJECUCION.md:97,119`) | Una misma medición de dos procesos se reutiliza para dos filas. |

Esta identificación es una inferencia por los literales, no una lista original
de los siete estados anteriores: no permite verificar independientemente qué
filas tenían exactamente `NO_MEDIDO`. Los formatos de las tres banderas están
documentados en `<repo>-worktrees\ors-c22-r\analisis\cambios\c22-instrumentacion.md:1-9`.

## N12: corrección y criterio

El guion y B registran el doble cobro como comportamiento observado, no como
comportamiento deseable (`C22-GUION.md:149-153,192`;
`C22-B-EJECUCION.md:96,131-133`). La corrección 712 registra rojo con segundo
premio 198 y verde con segundo premio 0 y saldo 1398
(`<repo>-worktrees\ors-c22-r\analisis\cambios\712-f9-no-recobra.md:21-35`).
El código de prueba actual exige saldo inalterado y una misión
(`<repo>-worktrees\ors-c22-r\game\Scripts\SelfTest.C22.cs:418-439`);
el mecanismo compara la foto de misiones de la carrera y marca el aterrizaje
(`<repo>-worktrees\ors-c22-r\game\Scripts\FlightIncome.cs:129-140`).
La evidencia es reportada por la unidad 712, no una repetición independiente.
Además, partidas v5 sin la foto conservan el comportamiento anterior
(`<repo>-worktrees\ors-c22-r\analisis\cambios\712-f9-no-recobra.md:13-16`).

El criterio cambió justificadamente de **observar el defecto** a **impedirlo**,
pero B sigue mostrando el literal antiguo y debe distinguirse del verde de 712.
El propio informe 712 describe al revés `n12` y `n12b`
(`712-f9-no-recobra.md:37-39`): el código asigna `premio2` a la carga con
guardado intermedio y `premio3` a la carga directa (`SelfTest.C22.cs:371-410,433-439`).
No altera los dos valores verdes reportados, pero sí su trazabilidad.

## Huecos y avisos que requieren seguimiento

1. **Matriz y recorrido.** C22-A sigue parcial: faltan campos por caso como seed,
   reloj, replay y estado esperado (`<repo>-worktrees\ors-c22-r\analisis\AUDITORIA-29-TAREAS.md:59`).
   B ejecuta por bandera (`C22-B-EJECUCION.md:37-41`), mientras C22 exige los
   nueve campos, control negativo de checkpoint, trazas y recorridos reales
   (`C22.md:8-13`).
2. **PASA con alcance menor.** N1 sólo cita validación de estructura; no muestra
   permanencia en editor ni aviso. N2 no muestra motivo de rechazo en interfaz.
   N3 no muestra carga desde disco. N4 no prueba ausencia de aviso. N5 declara
   expresamente que no guionó el reaterrizaje. N7 sólo cita que falla el desafío,
   no la ausencia de cobro ni conservación de uno completado. N9 omite destrucción
   del casco frágil. N11 no demuestra ambos casos de versión y paso, reinicio vacío
   y aviso HUD (`C22-GUION.md:181-191`; `C22-B-EJECUCION.md:85-95`).
3. **Puerta sin instrumentos nuevos.** B avisa que las tres banderas no están
   incluidas en `tools/verify.ps1` (`C22-B-EJECUCION.md:137-150`;
   `c22-instrumentacion.md:9-12`). El verde general comunicado por 712
   (`712-f9-no-recobra.md:41-43`) no demuestra por sí solo que la puerta incluya
   esas tres banderas.
4. **D-10 sí fue retomada.** B reportó que el registro estaba pendiente en su
   ejecución (`C22-B-EJECUCION.md:19-22`); en este árbol ya figura decidida
   opción (a) (`<repo>-worktrees\ors-c22-r\analisis\DECISIONES-PENDIENTES.md:197`).
   No corresponde mantener ese aviso histórico como pendiente actual.
5. **Ventana y reproducción.** La única ventana real declarada en el método es
   `--hud-test` (`C22-B-EJECUCION.md:34-36`); no acredita por sí sola las
   transiciones y entradas reales exigidas cuando corresponda (`C22.md:8-13`).
   Esta revisión no ejecutó la reproducción independiente requerida.

## Para el propietario

Completar C22-A y las pruebas faltantes con sus resultados y trazas; ejecutar y
reproducir independientemente los casos de mayor riesgo, incluida la corrección
N12 y sus límites de compatibilidad; decidir la integración de las tres banderas
en la puerta; vincular el resultado al SHA del candidato. Después reevaluar el
PASS de C22; esta revisión no modifica código, criterios ni registros previos.

## Key Learnings

- Medir un defecto esperado no equivale a demostrar que está corregido.
- Las 36 filas de B son un inventario propio; P1–P9 y los 13 pasos del guion
  no se convierten automáticamente en 36 recorridos acreditados.
- Un literal puede respaldar varias filas sin convertirse en varias mediciones
  independientes.
