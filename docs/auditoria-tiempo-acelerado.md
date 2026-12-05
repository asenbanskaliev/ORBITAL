# Auditoría de tiempo acelerado — 5 de diciembre de 2026

## Integración

Base antes de la tanda: `8d7740e5eb98282e9afedbf110e6cc9872d33718`.
Candidato conjunto tras las fusiones #381–#393: `9400aac28cd772d0054e03c5cb0aecfc3cfd0cc4`.

| PR | Evidencia |
| --- | --- |
| #381 | Cruces rasantes del mar, límite radial y comprobación final de superficie. |
| #382 | Escalera común, bloqueos iniciales y continuidad tras guardar. |
| #383 | Seis factores, 500 cambios reproducibles y consulta de escalera sin asignaciones. |
| #384 | Primer evento compartido, sin adelantar naves seguras por separado. |
| #385 | Mismos límites de ratón y teclado; ventanas de transferencia de la flota. |
| #386 | Ocho naves, 100 millones de segundos simulados, deriva, energía y momento angular. |
| #387 | Entradas y salidas breves de esfera de influencia. |
| #388 | Proximidad en un mismo marco, aviso y rechazo persistente de la escalera común. |
| #389 | Tres referencias DOP853 de SciPy 1.17.0 generadas fuera del motor. |
| #390 | Alarma de sesión, cinco intervalos, cancelación y corte exacto. |
| #391 | Modo visible y aviso geométrico del retorno a física. |
| #392 | Banco real de ventana Windows con controles ES/EN y aceleración máxima. |
| #393 | Bloqueo ante relojes previamente distintos; naves destruidas excluidas del reloj vivo. |

Todos esos PR tienen fusión confirmada en main. El [núcleo de #393](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47559324775) informó 1563 pruebas superadas, 0 fallos y 0 omitidas. Este número pertenece a ese candidato, no sustituye la ejecución conjunta posterior.

## Rendimiento acreditado

[Medición de #392](https://github.com/asenbanskaliev/ORBITAL/actions/runs/47559043654):
110,893 FPS medios; 35,016 FPS mínimos; 79,114 FPS p99 según el instrumento.
1110 cuadros en 10,010 s medidos, ocho naves y 248 piezas a ×5.000.000,
58.576.787,879 s simulados, sincronización verdadera.
Resolución efectiva 1028×720 y Microsoft Basic Render Driver mediante ANGLE.
VSync consultado como desactivado; sin fotogramas artificiales.
Es diagnóstico del agente, no aceptación de 60 FPS en el equipo objetivo.
Los controles en ventana se verificaron a 1280×720 ES y 1920×1080 EN.

## Puerta de auditoría

`tools/auditar-mutaciones-tiempo.ps1` exige una base verde, siete mutaciones
individuales detectadas por su prueba específica, restauración byte a byte del
código y nueva base verde. Se ejecuta en un agente desechable y guarda los TRX.
El flujo de ventana y esta auditoría se ejecutan juntos en GitHub. Su resultado
se acredita únicamente con las ejecuciones, no con este documento.

## Reservas que no deben confundirse con un cierre

- La alarma es de sesión; no se guarda en el archivo de partida.
- No se corrigen ni se falsean relojes desincronizados de partidas antiguas.
  Se bloquean los rieles. La nave apoyada sin ruedas conserva la semántica
  histórica de reloj congelado; no se sustituye aquí por un reloj universal.
- El margen de proximidad es conservador (radios envolventes más 100 m) y se
  aplica a naves en el mismo marco. Un cambio de cuerpo obliga a reevaluar.
- El aviso de mapa es una estimación geométrica, no garantía contra todos los
  eventos; no se representa como una órbita garantizada.
- El informe general de mutaciones del núcleo en #393 señaló 30 suites de 217
  sin auditoría registrada. La campaña negativa de esta tanda no equivale a
  auditar las 217 suites.
- Falta una revisión externa independiente y una medición en el equipo objetivo.
  No se sustituye esa evidencia por una aprobación propia.
