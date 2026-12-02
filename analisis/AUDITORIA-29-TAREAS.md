# Auditoría integral de las 29 tareas

Auditoría del catálogo `plan/TAREAS.json` (29 tareas: 7 de PRE19 y 22 de C19–C24)
contra el árbol real de `<repo>-worktrees\ors-auditoria-29`.

**Cierre inicial: 02/12/2026**, HEAD `541724761aa94984a8cbefecabeb0918b80522cb`,
rama `feat/auditoria-29`, `git status --short` sin líneas.

**Actualización posterior: 02/12/2026, misma jornada.** Se incorporó la evidencia
producida después del cierre inicial (ítems 697 a 728 y sus informes). Esta
actualización **no usó `git`** y **no ejecutó `dotnet` ni Godot**: es lectura y un
solo archivo escrito, éste. Las mediciones que aquí se citan son las que cada
informe registra; **no se re-midieron**.

Este documento **audita y no corrige**: no se tocó código, pruebas, `TODO.md`, el
paquete de `%TEMP%` ni otro informe.

Fuentes: `analisis/CONTRATO-HANDOFF.md`; del paquete
`%TEMP%\opencode\ORS-V3-2\ORBITAL_C19_C24_V3_2\`: `plan/TAREAS.json`,
`control/ACEPTACION.md`, `preparacion/INVENTARIO.md`, `ciclos/C19.md`…`C24.md`,
`plantillas/MANIFIESTO_FINAL.json`; y los informes del árbol que cada fila cita.

## Cómo se lee «estado»

- **COMPLETA**: el entregable que la tarea nombra existe y cubre su objetivo; eso
  **no** implica PASS del ciclo, que exige firma del propietario
  (`ACEPTACION.md:2,15,22`).
- **PARCIAL**: hay entregable, pero falta un elemento que el propio objetivo del
  paquete nombra, con su cita.
- **NO INICIADA**: nada ejecutado. Una tarea no ejecutada **no** es PARCIAL.
- **BLOQUEADA POR DECISIÓN**: no puede empezar sin una elección del propietario
  (`ACEPTACION.md:4`; `DECISIONES-PENDIENTES.md:46`).
- **BLOQUEADA POR TRABAJO**: no puede empezar sin trabajo previo no hecho.

Las filas que cambiaron de estado se leen como **«antes → ahora»**.

## Tabla de las 29

| ID | Estado real | Evidencia | Qué falta exactamente |
|---|---|---|---|
| `PRE19-E` | COMPLETA | `analisis/pre19/PRE19-E.md:3-6` (solo lectura, único archivo escrito); revisada por `PRE19-R.md:43-46`, `PRE19-R2.md:16-21`, `PRE19-R3.md:25-32` | Nada de la tarea. Su deuda medida (`PRE19-E.md:213-249`: `INTERMITENTE-C18` sin registro) sigue abierta como `T-N14` |
| `PRE19-J` | COMPLETA | `analisis/pre19/PRE19-J.md:1-12`; censo de 3 desafíos (`:64-101`), 28 banderas (`:161-202`), R09 (`:235-273`) | Nada de la tarea. El delta de R32 que dejó (`:274-349`) es `C22-A`, no esta fila |
| `PRE19-P` | COMPLETA | `analisis/pre19/PRE19-P.md:16-41` (once lectores), `:71-159` (puerta única), `:232-295` (R32) | Nada de la tarea. La matriz de fallo que habilita es `C21-A` |
| `PRE19-M` | COMPLETA | `analisis/pre19/PRE19-M.md:13-44` (hardware), `:45-91` (qué mide `--perf-test`), `:161-224` (baseline medida) | Nada de la tarea. Los escenarios de `C20.md:8` no son de este inventario |
| `PRE19-F` | COMPLETA | `analisis/pre19/PRE19-F.md:15-43` (modelos), `:44-111` (oráculos), `:207-244` (campañas candidatas) | Nada de la tarea. La elección de la variante de referencia es `D-3` (`DECISIONES-PENDIENTES.md`) |
| `PRE19-I` | COMPLETA | `analisis/pre19/PRE19-I.md:1-27` (SHA, reutilización), `:251-305` (catálogo adaptado), `:802-819` (39 criterios) | Nada de la tarea. Lo que no cierra es la **firma**: `PRE19-I.md:810` «Los treinta y nueve criterios están sin aprobación» |
| `PRE19-R` | COMPLETA | Tres revisiones independientes: `PRE19-R.md:18` (CON RESERVAS), `PRE19-R2.md:16` (CON RESERVAS), `PRE19-R3.md:25-36` (ACEPTADO CON RESERVAS; `:34` habilita reserva de C19–C24) | Nada de la tarea: la revisión se ejecutó tres veces y dictaminó. La puerta **no** es PASS: 0 de 39 aprobaciones (`PRE19-I.md:810`) |
| `C19-A` | COMPLETA | Reutilización declarada de `PRE19-F.md:15-110` + `analisis/c19/C19-CAMPANAS.md:249-292` (§1.0: tarjeta ↔ riesgo ↔ archivo); declaración con SHA en `PRE19-I.md:279` | Nada de la tarea. La matriz no queda «aprobada» porque ninguna tolerancia lo está (`DECISIONES-PENDIENTES.md:115`) |
| `C19-B` | COMPLETA (evidencia ampliada) | **Hoy 19 campañas** en `CampaignC01Tests.cs`…`CampaignC19Tests.cs` (`C19-CAMPANAS.md:1825`; 29 `[Fact]` en `:296`); reparto de dientes **8 de producción / 11 de oráculo o arnés** (`C19-CAMPANAS.md:347-353`); campaña C-19 verde 7/7 (`PRUEBAS-DIENTES-C19C.md:78-80`); última suite registrada 1286 (`PRUEBAS-DIENTES-728.md:91`) | Nada de ejecución. No **califica** sin la firma `fidelidad_fisica` (`TAREAS.json:180-197`; `DECISIONES-PENDIENTES.md:115-118`). La cifra de 1220 que publicaba esta fila quedó vencida; hoy rige la última medición registrada, no una de esta pasada |
| `C19-C` | **PARCIAL → COMPLETA** | `tests/Ors.Core.Tests/CampaignC19Tests.cs` cubre las tres mitades que faltaban: los cuatro escalones de física (`:141-225`), los diez de rieles (`:236-343`), la continuidad física→rieles y rieles→física (`:354-488`), y los tres subsistemas (`:499-662`); siete reglas con oráculo escrito en la prueba (`C19-CAMPANAS.md:1461-1524`); 7 de 7 mutaciones muerden (`PRUEBAS-DIENTES-C19C.md:15-23,46-49`) | Nada del objetivo de `TAREAS.json:205-213`. Reserva: la evidencia es el literal esperado/medido por regla (`C19-CAMPANAS.md:1563-1565`), no un CSV de trazas; el ciclo sigue sin `fidelidad_fisica` |
| `C19-R` | PARCIAL (motivo distinto) | El **tercer dictamen ya existe**: `analisis/c19/C19-R3.md:3-4` («dictamen emitido»), `:326-356` (veredicto «No cierra todavía» por cuatro correcciones de documento); el 701 las cerró (`TODO.md:825`). `analisis/c19/` no tiene `C19-R4` | Falta el veredicto de cierre **después del 701**: el último dictamen publicado dice «no cierra» por correcciones que ya se aplicaron (`C19-CAMPANAS.md:347-356`), y nadie re-emitió el veredicto |
| `C20-A` | PARCIAL | `analisis/c20/C20-PROTOCOLO.md:3-6` («**fija cómo se mide**, no mide… no califica nada»); `:26-56` (nueve métricas de `--perf-test`) | Faltan los **escenarios** de `C20.md:8` (menú, editor, lanzamiento, mapa, vuelo, aceleración temporal, múltiples objetos). Además el protocolo quedó vencido en `:546` («No hay instrumento de FPS»): el instrumento existe desde el 728 (`PRUEBAS-DIENTES-728.md:116-117`) y el protocolo no lo incorpora |
| `C20-B` | **BLOQUEADA POR DECISIÓN → PARCIAL** | Ejecutada como medición: `analisis/c20/C20-B-MEDICION.md:258-268` (nueve métricas con mediana, rango y techo, 5 corridas), `:380-391` (**veredicto `NO_MEDIDO`** contra los 60 FPS), `:409` (causa: 0 captura de fotograma; `--perf-test` es headless); objetivo y equipo fijados en `DECISIONES-APROBADAS-02DIC.md:25` y `:60` | Falta la métrica primaria. El instrumento se construyó después (`PRUEBAS-DIENTES-728.md:3-10,116-117`; `src/Ors.Core/Telemetry/FrameTimeCounter.cs`; `--fps-instrument`) y la campaña contra los 60 FPS es el **729**, abierto (`TODO.md:853`) |
| `C20-R` | NO INICIADA | No existe `analisis/c20/C20-R*` (`analisis/c20/` solo tiene `C20-PROTOCOLO.md` y `C20-B-MEDICION.md`); dependencia `C20-B` en `TAREAS.json:348-361` | Todo. La medición que debería revisar es `NO_MEDIDO` y la segunda pasada (729) no corrió |
| `C21-A` | COMPLETA | `analisis/c21/C21-MATRIZ.md:64-283` (13 filas de fallo), `:284-383` (canario C1–C4), `:461-493` (cobertura y resumen medido) | Nada del inventario. El canario está **diseñado y no ejecutado** (`:3-6`); demostrar el aislamiento de `user://` es precondición de `C21-B` (`6.4-2`, `DECISIONES-PENDIENTES.md:135`) |
| `C21-B` | **NO INICIADA → COMPLETA** | `analisis/c21/C21-B-EJECUCION.md:28-34` (9 de 9 fallos ejecutados, 3 pérdidas de datos medidas), `:36-46` (pérdidas con su condición); segunda pasada contra el árbol corregido en `C21-B2-EJECUCION.md:18-26`; revisión adversarial en `C21-R-ADVERSARIAL.md:388-397` | Nada de la tarea: la matriz se ejecutó dos veces. Lo que sigue abierto son **defectos y correcciones** posteriores (`724`, `725`), no el entregable |
| `C21-C` | **BLOQUEADA POR DECISIÓN → NO INICIADA** | Decisión aprobada: campañas de **120, 600 y 1800 s reales**, con tiempo simulado verificado (`DECISIONES-APROBADAS-02DIC.md:11,61`). No hay artefacto de ejecución en `analisis/c21/` (solo `C21-MATRIZ.md`, `C21-B-EJECUCION.md`, `C21-B2-EJECUCION.md`, `C21-R-ADVERSARIAL.md`, `D6-LIMITE.md`) | Todo: tramos, tiempos de pared y simulado, tendencia de memoria. El dossier sigue publicando la fila como `pendiente` (`DECISIONES-PENDIENTES.md:343`) |
| `C21-R` | NO INICIADA | No existe `analisis/c21/C21-R.md` ni un veredicto de ciclo; `C21-R-ADVERSARIAL.md:1-22` es la revisión del **711** sobre las correcciones de persistencia, no el cierre de C21; dependencias `C21-B` y `C21-C` (`TAREAS.json:362-376`) | Todo. `C21-C` no corrió y el último estado de la persistencia medido (`724`, `725`) no tiene una matriz repetida después |
| `C22-A` | PARCIAL | `analisis/c22/C22-GUION.md:18-51` (camino mínimo pantalla por pantalla), `:126-204` (9 checkpoints y 13 controles negativos); pero `:197-206` («**No hay corrida observada**… no califica») | Falta la matriz E2E de `C22.md:10`: seed, reloj, timeout, replay y estado esperado por caso. La ejecución del 702/`C22-B` mide por bandera, no un recorrido continuo (`C22-B-EJECUCION.md:37-39`) |
| `C22-B` | **BLOQUEADA POR DECISIÓN → COMPLETA** | Ejecutada con `D-10` opción (a): `analisis/c22/C22-B-EJECUCION.md:14-17` (lista fijada), `:43-119` (36 filas: 10 pantallas, 3 desafíos, 2 tutoriales, 13 controles, 8 checkpoints), `:121-125` (**36 medidos, 0 no medidos**), `:96` (N12 confirma doble pago) | Nada de la tarea. El ciclo no puede PASS: N12 confirma un defecto (`C22.md:13`), y `C22-R` no existe |
| `C22-R` | NO INICIADA | No existe `analisis/c22/C22-R*`; depende de `C22-B` (`TAREAS.json:377-390`) | Todo. La revisión debe pronunciarse sobre el N12 confirmado y sobre la lista de `D-10` |
| `C23-A` | COMPLETA | `analisis/c23/C23-VISUAL.md:149-201` (34 criterios X1–X34 con instrumento, veredicto esperado y fuente), `:121-146` (foco y teclado) | Nada del inventario, con una reserva: `C23.md:14` pide «lista XAG **aplicable/no aplicable**» y solo X34 se declara «fuera de alcance» (`C23-VISUAL.md:201`); las otras 33 no llevan esa columna |
| `C23-B` | **NO INICIADA → PARCIAL** | `analisis/c23/C23-B-EJECUCION.md:88-123` (34 criterios medidos en `1280x720` y `1920x1080`), `:125-134` (1280: 5 pasan / 3 fallan / 25 no medidos; 1920: 4 / 4 / 24), `:177-178` (**solo 9 con veredicto medido**). Posteriores: X17 reclamado como defecto del escritorio (`PRUEBAS-DIENTES-722.md:183-190`), X25/X26/X27 con diente en la cadena citada (`PRUEBAS-DIENTES-723.md:58-64`) | Faltan 25 y 24 criterios sin medir (`:136-155`), y el **cuerpo** del hub y de la tienda sigue en castellano (`PRUEBAS-DIENTES-723.md:73-82`), cuyo criterio es el **727**, abierto (`TODO.md:851`) |
| `C23-H` | BLOQUEADA POR DECISIÓN (sin cambio) | `C23.md:8` («Participante real, no agente simulando persona… BLOQUEADA o EXCEPCION_AUTORIZADA por propietario»); `DECISIONES-APROBADAS-02DIC.md:49-51,66` (sigue necesitando al propietario); `DECISIONES-PENDIENTES.md:198` | Todo. La decisión visual se aprobó en su parte automatizada, pero **no** si habrá persona jugando ni si se registra excepción con deuda |
| `C23-R` | NO INICIADA | No existe `analisis/c23/C23-R*`; depende de `C23-B` y `C23-H` (`TAREAS.json:391-405`) | Todo |
| `C24-A` | **BLOQUEADA POR DECISIÓN → PARCIAL** | Exportación real: `analisis/c24/C24-A-EXPORTACION-REAL.md:27-44` (plantillas `4.7.2.stable.mono`, SHA512 contra `SHA512-SUMS.txt`, `MATCH=True`), `:97-104` (un preset `Windows Desktop`, `x86_64`), `:160-165` (**191 archivos / 190 514 495 B**), `:195-226` (el binario arranca con código 0); autorización en `DECISIONES-APROBADAS-02DIC.md:13-14,63` | Falta el **archivo de licencias** que enumera `C24.md:9` y el exportador no emite (`C24-A-EXPORTACION-REAL.md:185,233`); el inventario con SHA256 cubre seis archivos, no los 191 (`:167-174`). Icono y firma están declarados como huecos que no bloquean la generación (`:228-234`) |
| `C24-B` | NO INICIADA (ya registrada) | No existe `analisis/c24/C24-B-ENTORNO-LIMPIO.md`; ítem abierto en `TODO.md:854`; depende de `C24-A` (`TAREAS.json:429-446`) | Todo: arranque, misión, guardado, cierre en perfil limpio (`C24.md:9`) |
| `C24-C` | NO INICIADA (ya registrada) | No existe `analisis/c24/C24-C-REGRESION.md`; ítem abierto en `TODO.md:855`; depende de `C24-A` (`TAREAS.json:447-463`) | Todo: regresión exacta sobre el SHA del binario exportado (`C24.md:9,12`) |
| `C24-R` | NO INICIADA | No existe `analisis/c24/C24-R*` ni `MANIFIESTO_FINAL.json` en el árbol (`Get-ChildItem -Recurse -Include MANIFIESTO*` → 0 archivos); sin ítem en `TODO.md` | Todo: manifiesto, veredicto y transferencia (`C24.md:11-12`) |

## Respuesta verificada a la pregunta de `C19-C`

El encargo original preguntaba si la campaña `C-14` («física contra rieles desde
el mismo estado y 10 períodos») cubre «comparar aceleración temporal». Se leyó la
campaña, no el resumen. **Lo que sigue es el estado del 02/12, antes del 700**;
la actualización va al final de la sección.

`TAREAS.json:205` pide «Comparar aceleración temporal y subsistemas aplicables» y
`:212` pide «trazas de subsistemas». `C19.md:11` define lo exigible para
aceleración temporal: «comparar mismo tiempo simulado, eventos, estados e
invariantes. No confundir tiempo real con simulado».

Lo que `C-14` **sí** cubre (`CampaignC14Tests.cs:87-185`):

- mismo estado inicial para las dos rutas (`:102-106`);
- física avanzada en tramos de 0,5 s hasta `T` (`:108-118`) contra la energía de
  los elementos (`:100`, `:123-131`);
- rieles a `Warp.MaxIndex` con `Speed = 5e6` y `Advance(T/5e6)`, con
  `Mode == OnRails`, `RailsOrbit != null` y `Time == T` a 1e-12 (`:133-156`);
- **10 períodos en una sola llamada**, tiempo exacto y energía en 1e-12
  (`:158-176`), y el contraste de cotas (`:181-184`).

Lo que `C-14` **no** cubre:

1. **Comparación entre escalones de warp.** `C-14` usa solo `MaxIndex`; no
   contrasta 2×, 3×, 5×, 25×… contra física al mismo tiempo simulado.
2. **Continuidad de estado en el cambio de modo** física→rieles→física.
3. **Subsistemas bajo aceleración.** En rieles no se calculan fuerzas
   (`src/Ors.Core/Physics/FlightSimulator.cs:462-464`).
4. **Eventos bajo warp**: los cubre `C-16` (`CampaignC16Tests.cs:78,95`), no `C-14`.
5. **Trazas**: ninguna campaña emitía CSV ni traza de subsistemas.

Y un dato de método: el diente de `C-14` es **de oráculo**
(`C19-CAMPANAS.md:319`), es decir, el rojo se produjo cambiando el valor esperado
dentro de la prueba y `src/` no se tocó (`C19-CAMPANAS.md:337-343`).

**Conclusión al cierre inicial:** `C-14` cubría la mitad de propagación de
«aceleración temporal» y la segunda mitad de su tarjeta (10 períodos sin
integrar). **No cubría** la comparación entre escalones, la continuidad de modo
ni ningún subsistema, y no había trazas. `C19-C` quedaba **PARCIAL**.

**Actualización (ítems 700 y 715).** `CampaignC19Tests.cs` cubre los tres huecos
con siete reglas: los cuatro escalones de física y los diez de rieles
(`CampaignC19Tests.cs:141-343`), los dos sentidos del cambio de modo (`:354-488`)
y los tres subsistemas medibles —combustible, calor y rampa del anillo—
(`:499-662`), con oráculo escrito en la prueba (`:734-800`). La tarjeta
`C-19` está en `C19-CAMPANAS.md:1454-1583` y la campaña tiene 7 de 7 mutaciones
que muerden (`PRUEBAS-DIENTES-C19C.md:15-23`). La traza es el literal
esperado/medido que imprime cada regla (`C19-CAMPANAS.md:1563-1565`); **no** hay
CSV. Por eso `C19-C` pasa a **COMPLETA** con esa reserva declarada.

---

## 1. Criterios de aceptación por ciclo

Contraste con `ACEPTACION.md:4`, más `:2` (todo ciclo exige revisión de autor
distinto y resolución de defectos) y `:15` (PRE19) y `:22` (campos V3.2).

| ciclo | criterio del paquete (`ACEPTACION.md:4`) | ¿Cumple? | Evidencia |
|---|---|---|---|
| PRE19 | PASS independiente, SHA inventariado y SHA de C18, reutilización justificada (`:15`) | **NO** | SHA declarados (`PRE19-I.md:22-27`) y reutilización medida (`:29-62`); pero `PRE19-R3.md:28-32` deja «0 de 39 criterios aprobados» y `PRE19-I.md:810` lo confirma. La puerta habilita reserva, no PASS |
| C19 | comparaciones con tolerancias congeladas, resultados en límites, cobertura y límites documentados | **NO** | Tolerancias **derivadas pero no aprobadas** (`DECISIONES-PENDIENTES.md:115`, `6.2-2` `pendiente`). `C19-C` ya está completo (19 campañas, 29 `[Fact]`: `C19-CAMPANAS.md:1825`) y el tercer dictamen existe (`C19-R3.md:326-356`), pero dictaminó «no cierra» y no se re-emitió después del 701 (`TODO.md:825`). Falta además `fidelidad_fisica` |
| C20 | escenarios reproducibles en hardware y objetivos aprobados, sin regresión fuera de presupuesto | **NO** | Hay objetivo (60 FPS) y equipo aprobados (`DECISIONES-APROBADAS-02DIC.md:25`), y una medición (`C20-B-MEDICION.md:258-268`), pero la métrica primaria es **`NO_MEDIDO`** (`:380-391`): no existía instrumento de fotograma al medir. El instrumento se construyó después (`PRUEBAS-DIENTES-728.md:116-117`) y la campaña 729 no corrió (`TODO.md:853`). `C20-A` sigue sin la matriz de escenarios |
| C21 | recuperación y concurrencia probadas, campaña de duración aprobada ejecutada, sin pérdida no permitida | **NO** | La matriz se ejecutó dos veces (`C21-B-EJECUCION.md:28-34`; `C21-B2-EJECUCION.md:18-26`) y la revisión adversarial midió que **cinco de seis requisitos caen** (`C21-R-ADVERSARIAL.md:390-397`); `724` y `725` corrigieron R1/R4/R5 y los validadores, sin matriz posterior. La duración está aprobada (120/600/1800 s: `DECISIONES-APROBADAS-02DIC.md:11`) pero `C21-C` no corrió |
| C22 | todas las misiones declaradas obligatorias pasan | **NO** | La lista está fijada y ejecutada (36 filas, 0 no medidas: `C22-B-EJECUCION.md:121-125`), pero **N12 confirma doble pago** (`:96`) y no hay `C22-R` |
| C23 | pruebas automáticas y heurísticas pasan; prueba humana real o excepción explícita con deuda | **NO** | Automatizada parcial: 9 de 34 criterios con veredicto medido (`C23-B-EJECUCION.md:177-178`); el cuerpo del hub y de la tienda sigue en castellano (727 abierto) y la parte humana sigue bloqueada (`DECISIONES-APROBADAS-02DIC.md:49-51`) |
| C24 | distribución exacta ejecutada y validada en entorno limpio, puerta integral y revisión independiente | **NO** | Hay un artefacto exportado que arranca (`C24-A-EXPORTACION-REAL.md:160-226`), pero falta el archivo de licencias (`:185,233`), el entorno limpio es `C24-B` (`TODO.md:854`), la regresión es `C24-C` (`:855`) y no hay manifiesto ni revisión |

Ningún ciclo puede declarar PASS. `ACEPTACION.md:2` lo cierra: «Un ciclo requiere
sus requisitos obligatorios, evidencias, revisión distinta del autor y resolución
de defectos. Una excepción no equivale a PASS.»

## 2. Requisitos del manifiesto final

No existe manifiesto que declarar: la búsqueda de `MANIFIESTO*` en el árbol
devuelve **0 archivos**, y la plantilla `plantillas/MANIFIESTO_FINAL.json` está
íntegra en `null`/`PENDIENTE`. Se auditan los tres requisitos contra los hechos.

| requisito | ¿Se cumple hoy? | Evidencia |
|---|---|---|
| `pruebas.suites_pendientes = 0` | **SÍ, medido** | La última medición registrada da **177 suites, 177 con al menos una auditoría, 0 sin auditoría** (`PRUEBAS-DIENTES-C19C.md:100-105`); la anterior dio 176/176 (`C19-R3.md:224-233`). `ESTADO.md:44` todavía publica 176 de 176. Falta declararlo en el manifiesto |
| `pruebas.no_medidas = 0` | **NO** | Del lado de la suite sí: 0 omitidas (`ESTADO.md:40`). Del lado gráfico, de campañas y de rendimiento no: `C23-B` deja 25 y 24 criterios sin medir (`C23-B-EJECUCION.md:127-130`), la métrica primaria de C20 es `NO_MEDIDO` (`C20-B-MEDICION.md:380-384`) y el foco sigue `NO_MEDIDO` porque `FOCUSTEST` no existe (`DECISIONES-PENDIENTES.md:158`; 0 coincidencias en `src/`, `game/`, `tests/` y `tools/`) |
| `deuda_heredada` resuelta o aceptada | **NO** | 13 IDs en la plantilla (`MANIFIESTO_FINAL.json:151-229`). **615 sí está RESUELTA por medición**, no por excepción: el 649 hizo que `verify.ps1` corra **solo** `--hud-test` con ventana (`verify.ps1:1253`), y el 650 corrigió la captura hasta `nave_px=32` (`analisis/615-HUD-VENTANA.md:26-39`; `TODO.md:743`). `R36` también quedó resuelto por medición (177/177). Sin resolver: `R20` (`pre19-matriz.csv:21`), `R32` (`:33`), `R18`/`R25` (`:19,26`), `R34`/`R35`/`R44` (`:35,36,45`), `R21` (`:22`), `R16` —tiene campaña escrita (`CampaignC16Tests.cs`) pero su fila sigue «mitad hecha» (`:17`)— e `INTERMITENTE-C18` sin registro (`PRE19-E.md:213`) |

Sobre `615`: la exigencia de `ACEPTACION.md:22` es «**615 exige resolución, no
excepción**». El 649 la resolvió en la puerta y el 650 en el instrumento: la
familia mide con ventana y en headless publica `NO_MEDIDO`
(`analisis/615-HUD-VENTANA.md:31,54-57`), que es el comportamiento que
`C23.md:19` admite. Lo que falta no es la resolución, es registrarla como
`RESUELTA` con su SHA final en el manifiesto.

## 3. Trabajo pendiente NO registrado en `TODO.md`

`TODO.md` tiene **4 ítems `[ ]`** —`727` (`:851`), `729` (`:853`), `730` (`:854`)
y `731` (`:855`)—, **745 `[x]`** y **2 `[~]`** (`:22` P12 y `:307` 173
APLAZADA). El cierre inicial medía 0 `[ ]` y 714 `[x]`; esa cifra quedó vencida.
Lo que sigue es trabajo real que hoy no tiene fila.

Lo que **dejó de faltar**: `727`, `729`, `C24-B` y `C24-C` ya tienen ítem
abierto (`TODO.md:851,853,854,855`), así que no figuran aquí.

1. **`pre19-matriz.csv` quedó vencido en ocho filas y no declara su SHA.** El CSV
   no tiene encabezado de vigencia (a diferencia de `PRE19-I.md:1-27`), así que se
   lee como documento vivo. `R01` dice «abierto» y `C-15` está escrita
   (`pre19-matriz.csv:2` contra `CampaignC15Tests.cs`); `R15` «abierto (parcial)» y
   `C-08a` existe (`:16`); `R16` «abierto (mitad hecha)» y `C-16` tiene dos mitades
   (`:17`); `R22` «abierto» y `C-17` existe (`:23`); `R42` «abierto» y `C-18`
   existe (`:43`); `R36` «2 suites nuevas sin auditoría» contra 177/177 (`:37`);
   `N-03` «abierto» contra `TODO.md:751` cerrado (`:50`); **y `N-05` «no hay
   `export_presets.cfg`» contra `game/export_presets.cfg`, que existe desde el
   `C24-A`** (`:52`).
2. **`INTERMITENTE-C18` sigue sin registro** (`PRE19-E.md:213-249`; exige
   RESUELTA con evidencia o ACEPTACIÓN expresa, `ACEPTACION.md:22`). Su destino,
   `T-N14`, solo existe como etiqueta interna (`PRE19-I.md:327`) y no figura en
   `TODO.md` ni en `TAREAS.json`; la única aparición de «INTERMITENTE» en
   `TODO.md` es el 622, que persiste logs y no registra el fallo.
3. **`T-N15`: el supervisor solo vive en prosa** (`PRE19-I.md:328`; N-12 en
   `pre19-matriz.csv:59`) y `ACEPTACION.md:8` exige «registrar ID y cómo
   reanudar». La única aparición de «supervisor» en `TODO.md` es el 620, que
   inventarió su estado; no hay ítem de corrección.
4. **`T-N16`: `piezas.json` sin ruta viva** (`PRE19-I.md:329`; N-10 en
   `pre19-matriz.csv:57`). Medido hoy: 0 referencias a `piezas.json` en `src/` y
   `game/Scripts/`.
5. **`T-N08`: `GravityAtRadius` sin la guarda de 1e-12** que sí tiene `GravityAt`
   (`src/Ors.Core/World/CelestialBody.cs:196` contra `:205`; N-07 en
   `pre19-matriz.csv:54`).
6. **`T-N11`/`T-N12`/`T-N07`**: versión de `WorldSave`/`TutorialSave` (`R44`), guarda
   del catálogo contra `PIEZAS-REALES` (`R09`) y fila de especificación de
   `D-04`/`D-09`/`D-10` (`PRE19-I.md:318-326`). Ninguna tiene fila en `TODO.md`.
7. **`T-N17`: el bloque `FOCUSTEST` no existe** y por eso el criterio `6.6.1-1` es
   `NO_MEDIDO` (`DECISIONES-PENDIENTES.md:158`). Medido hoy: 0 coincidencias de
   `FOCUSTEST` en `src/`, `game/Scripts`, `tests/` y `tools/`.
8. **`T-C14-14`: round-trip de flota con orden verificado** (`R21`,
   `pre19-matriz.csv:22`). Sigue sin implementar y sin fila.
9. **Cifras vencidas que sobrevivieron a los ítems 655/661/665**:
   `C12-ACEPTACION.md:42-43` publica 1080 casos y 27 escenas; `PROGRESO.md:1495-1496`
   publica 1063 casos en 127 suites; `COLA-UNIDADES.md:283` publica 126/126 y 1049.
   Hoy las últimas mediciones registradas son 1227 en 177 suites
   (`PRUEBAS-DIENTES-C19C.md:86,101`) y 1286 (`PRUEBAS-DIENTES-728.md:91`), y 28
   escenas (`README.md:134`). **Nuevo**: `ESTADO.md:37-39` sigue publicando
   1220 casos y 176 suites.
10. **La persistencia no tiene matriz repetida después del `724` y el `725`.**
    `C21-B2` midió contra `708`/`709`/`710` y dejó tres pérdidas; el `711` midió
    que cinco de seis requisitos caían (`C21-R-ADVERSARIAL.md:390-397`); el `724`
    corrigió R1/R4/R5 (`PRUEBAS-DIENTES-724.md:73-78`) y el `725` los dos
    validadores (`PRUEBAS-DIENTES-725.md:61-64`). Ningún informe repite la matriz
    contra ese árbol. No tiene fila.
11. **El archivo de licencias del artefacto no está asignado.** `C24.md:9` lo
    enumera y el exportador no lo emite (`C24-A-EXPORTACION-REAL.md:233`); los
    ítems 730 y 731 cubren entorno limpio y regresión, no redactar el archivo.
12. **`COLA-UNIDADES.md:594` dice «65 decisiones»** y el dossier cuenta **66**
    (`DECISIONES-PENDIENTES.md:359`; la fila F la agregó el 695).
13. **El «Aviso de formato» de `cobertura-mutacion.ps1` no está vacío** (2 tablas,
    9 filas: `PRUEBAS-DIENTES-C19C.md:108-110`). La decisión del 676 fue dejarlas
    (`TODO.md:801`), pero ninguna fila lo registra como deuda aceptada.
14. **El dossier no está reconciliado con lo aprobado.** `DECISIONES-PENDIENTES.md:46`
    dice «`pendiente` en las 74 filas. Ninguna se marca decidida», mientras `:197`
    marca `D-10` como `DECIDIDA`, y `D-8`, `D-9`, `D-11` y `presupuesto_resistencia`
    siguen `pendiente` (`:195,196,198,343`) pese a `DECISIONES-APROBADAS-02DIC.md`.
    No tiene fila.
15. **El veredicto de cierre de C19 no se re-emitió** (ver `C19-R` en la tabla) y
    **el manifiesto final nunca se llenó**: `ACEPTACION.md:6,8` lo exige y no hay
    archivo. El dictamen que faltaba ya existe (`C19-R3.md:326-356`).

## 4. Decisiones del propietario: qué sigue bloqueando

El dossier registra **74 filas con 66 decisiones distintas** y publica las 74 como
`pendiente` (`DECISIONES-PENDIENTES.md:46,359`). El registro de aprobación es
`analisis/DECISIONES-APROBADAS-02DIC.md:3-5` («fuente de verdad de lo aprobado»);
el dossier no se actualizó con él. Estado por decisión que el catálogo liga a una
tarea:

| decisión | estado hoy | bloquea |
|---|---|---|
| `fidelidad_fisica` (D-4, D-6, D-7, D-13 y la lectura de R07/R41) | **pendiente** (`DECISIONES-PENDIENTES.md:191,193,194,200`; `C19-R3.md:310-322`) | `C19-B` y `C19-C` no pueden **calificar** (`TAREAS.json:180-215`), y `C19-R` no puede cerrar |
| `hardware_objetivo`, `presupuesto_rendimiento`, `plataformas` (`D-8`) | **APROBADA 02/12**: 60 FPS e i7-1165G7 (`DECISIONES-APROBADAS-02DIC.md:25,60`) | Ya no bloquea `C20-B`: se ejecutó. Los criterios `6.3-1` y `6.3-2` siguen `pendiente` (`DECISIONES-PENDIENTES.md:124-125`), así que C20 no puede PASS |
| `contrato_persistencia` (`D-1`, `D1`–`D8`) | **pendiente** (`DECISIONES-PENDIENTES.md:188`) | `C21-B` midió, pero el contrato no está decidido y `C21-R` no puede cerrar |
| `presupuesto_resistencia` | **APROBADA 02/12**: 120 / 600 / 1800 s reales (`DECISIONES-APROBADAS-02DIC.md:11,61`) | Desbloquea `C21-C`, que no corrió. El dossier la sigue publicando `pendiente` (`:343`) |
| `alcance_misiones` (`D-10`) | **DECIDIDA 02/12 — opción (a)** (`DECISIONES-PENDIENTES.md:197`; `DECISIONES-APROBADAS-02DIC.md:12,65`) | `C22-B` ejecutada; `C22-R` detrás |
| `alcance_visual` (`D-11`, parte automatizada) | **APROBADA 02/12**: 1280×720 y 1920×1080 (`DECISIONES-APROBADAS-02DIC.md:16,62`) | Desbloqueó `C23-B`, ejecutada en parte |
| `validacion_humana` (`D-11`, parte humana) | **pendiente**: «sigue necesitando al propietario» (`DECISIONES-APROBADAS-02DIC.md:49-51,66`) | `C23-H` (**bloqueada**); `C23-R` detrás |
| `plataformas` (`D-9` = `D-C24-1`) | **APROBADA 02/12**: Windows x64, un preset, una plantilla (`DECISIONES-APROBADAS-02DIC.md:13-14,63`) | Desbloqueó `C24-A`, ejecutada con los huecos de su fila. `C24-B`, `C24-C` y `C24-R` siguen pendientes |

Además, los **39 criterios congelados están sin aprobación** (`PRE19-I.md:810`;
`PRE19-R3.md:28-32`). `DECISIONES-APROBADAS-02DIC.md:37-42` ordena revisarlos y
fijarlos **antes** de las pruebas calificantes, y no registra ninguna firma. Sin
esa firma C20, C21 y C23 no pueden declarar PASS aunque midan, y C22 y C24
heredan la misma puerta.

Dos decisiones no bloquean ninguna de las 29 pero condicionan su cierre:
`173`/`D-5` está APLAZADA por el propietario (`TODO.md:307`) y afecta el nombre
del binario de C24 (`C24-EXPORTACION.md:288-298`); `D-3` (variante de referencia
de cuatro piezas) es el delta de `R09`/`T-N12`, que no tiene tarea en el catálogo.

---

## Cambios desde el 02/12/2026

Cambios de estado respecto del cierre inicial de esta misma jornada:

| tarea | 02/12/2026 (cierre inicial) | hoy | evidencia |
|---|---|---|---|
| `C19-C` | PARCIAL | **COMPLETA** | `CampaignC19Tests.cs:141-662` (siete reglas); `C19-CAMPANAS.md:1454-1583`; `PRUEBAS-DIENTES-C19C.md:15-23,44-49` |
| `C19-R` | PARCIAL (faltaba el tercer dictamen) | PARCIAL (falta el veredicto posterior al 701) | `C19-R3.md:326-356`; `TODO.md:825` |
| `C20-A` | PARCIAL | PARCIAL (protocolo vencido en `:546`) | `C20-PROTOCOLO.md:546` contra `PRUEBAS-DIENTES-728.md:116-117` |
| `C20-B` | BLOQUEADA POR DECISIÓN | **PARCIAL** | `C20-B-MEDICION.md:380-391` (`NO_MEDIDO`); instrumento en `PRUEBAS-DIENTES-728.md:116-117`; campaña `TODO.md:853` |
| `C21-B` | NO INICIADA | **COMPLETA** | `C21-B-EJECUCION.md:28-34`; segunda pasada `C21-B2-EJECUCION.md:18-26` |
| `C21-C` | BLOQUEADA POR DECISIÓN | **NO INICIADA** | `DECISIONES-APROBADAS-02DIC.md:11,61`; sin artefacto en `analisis/c21/` |
| `C22-B` | BLOQUEADA POR DECISIÓN | **COMPLETA** | `C22-B-EJECUCION.md:121-125` (36 medidos, 0 no medidos) |
| `C23-B` | NO INICIADA | **PARCIAL** | `C23-B-EJECUCION.md:88-134,177-178`; `PRUEBAS-DIENTES-722.md:183-190`; `PRUEBAS-DIENTES-723.md:58-64` |
| `C24-A` | BLOQUEADA POR DECISIÓN | **PARCIAL** | `C24-A-EXPORTACION-REAL.md:160-226`; licencias en `:185,233` |

Sin cambio de estado, con evidencia ampliada: `C19-B` pasa de 18 a **19**
campañas y de «11 de 18 de oráculo o arnés» a **8 de producción / 11 de oráculo o
arnés** (`C19-CAMPANAS.md:347-353`). No cambia ninguna de las siete filas de
PRE19 ni `C19-A`, `C21-A`, `C23-A`, `C22-A`, `C20-R`, `C21-R`, `C22-R`,
`C23-H`, `C23-R`, `C24-B`, `C24-C` ni `C24-R`.

## Recuento final

**14 completas, 6 parciales, 8 no iniciadas, 1 bloqueada por decisión, 0
bloqueadas por trabajo.**

Aritmética por fila, contada en la tabla: **14 + 6 + 8 + 1 = 29**.

- Completas (14): `PRE19-E`, `PRE19-J`, `PRE19-P`, `PRE19-M`, `PRE19-F`,
  `PRE19-I`, `PRE19-R`, `C19-A`, `C19-B`, `C19-C`, `C21-A`, `C21-B`, `C22-B`,
  `C23-A`.
- Parciales (6): `C19-R`, `C20-A`, `C20-B`, `C22-A`, `C23-B`, `C24-A`.
- No iniciadas (8): `C20-R`, `C21-C`, `C21-R`, `C22-R`, `C23-R`, `C24-B`,
  `C24-C`, `C24-R`.
- Bloqueadas por decisión (1): `C23-H`.

Por ciclo: PRE19 7/0/0/0; C19 3/1/0/0; C20 0/2/1/0; C21 2/0/2/0; C22 1/1/1/0;
C23 1/1/1/1; C24 0/1/3/0 (completas/parciales/no iniciadas/bloqueadas).

Respecto del cierre inicial (11 completas, 4 parciales, 9 no iniciadas, 5
bloqueadas), cambian de estado **ocho** tareas: `C19-C`, `C20-B`, `C21-B`,
`C21-C`, `C22-B`, `C23-B`, `C24-A` y `C19-R` (esta última conserva PARCIAL con
otro motivo).

Ninguna tarea del catálogo puede declarar PASS hoy: la firma de los 39 criterios
está en 0 de 39, PRE19 y C19 no pueden cerrar por falta de firma y de veredicto
final, y C20, C21, C22, C23 y C24 tienen al menos una tarea que no ha empezado o
un requisito medido como fallo.

## Filas no verificables en esta pasada

- **Cifra viva de la suite y del índice de mutación.** No se ejecutó `dotnet`
  (la máquina está reservada para una medición de rendimiento). Se publica la
  **última cifra registrada** en cada informe citado, no una medición de hoy.
- **Las siete filas de PRE19** (`PRE19-E`, `PRE19-J`, `PRE19-P`, `PRE19-M`,
  `PRE19-F`, `PRE19-I`, `PRE19-R`) **no se re-abrieron** en esta pasada: no se
  cambió su estado y se conserva la cita del cierre inicial. Causa: ninguna
  evidencia posterior las menciona.
- **`C23-A` y `C21-A`** se conservan sin cambio por la misma razón; de `C23-A` no
  se releyó la tabla de 34 criterios, solo se verificó que el archivo sigue siendo
  la fuente que el ciclo usa.
- **`PRE19-R3.md`** existe en el árbol y se citó por su contenido; no se verificó
  su fecha de creación, porque esta unidad no usa `git`.

## Comandos usados

Cierre inicial (02/12/2026, autorizado entonces):

`text
git rev-parse HEAD
  541724761aa94984a8cbefecabeb0918b80522cb
git status --short
  (sin líneas)
dotnet test <repo>-worktrees\ors-auditoria-29\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --nologo
  Correctas! - Con error:     0, Superado:  1220, Omitido:     0, Total:  1220, Duración: 9 s - Ors.Core.Tests.dll (net8.0)
Get-ChildItem tests\Ors.Core.Tests -Filter CampaignC*.cs | Measure-Object
  Count: 18
Select-String -SimpleMatch '[ ]' TODO.md | Measure-Object
  Count: 0
`

Actualización (02/12/2026, solo lectura; **sin `dotnet`, sin Godot y sin `git`**):

`text
Get-ChildItem analisis -Recurse -File | Select-Object -ExpandProperty FullName
Get-ChildItem tests\Ors.Core.Tests -Filter CampaignC*.cs | Measure-Object
  Count: 19
Select-String -Path TODO.md -SimpleMatch '[ ]' | Measure-Object
  4 ítems (727, 729, 730, 731) más la línea de convención
Select-String -Path TODO.md -SimpleMatch '[x]' | Measure-Object
  745
Get-ChildItem -Recurse -Include MANIFIESTO* -File | Measure-Object
  Count: 0
Test-Path game\export_presets.cfg; Test-Path game\Ors.Game.slnx
  True; True
Test-Path src\Ors.Core\Telemetry\FrameTimeCounter.cs
  True
Select-String -Path src\...\CelestialBody.cs -Pattern 'GravityAtRadius|if \(sqr < 1e-12\)'
  196; 205
Select-String -Path <src, game, tests, tools> -SimpleMatch 'FOCUSTEST'
  0
Select-String -Path <src, game> -SimpleMatch 'piezas.json'
  0
`

## Key Learnings

- La distinción que ordena toda la auditoría es **entregado ≠ calificado**: 14
  tareas están completas y aun así ningún ciclo puede declarar PASS porque la
  firma de los 39 criterios está en 0 (`PRE19-I.md:810`).
- El estado cambió sobre todo por **decisiones aprobadas el 02/12**: cinco tareas
  dejaron de estar bloqueadas (`C20-B`, `C21-C`, `C22-B`, `C23-B`, `C24-A`) y tres
  de ellas ya produjeron entregable; una (`C23-H`) sigue esperando al propietario.
- **Medir no es aprobar**: `C20-B` ejecutó y publicó `NO_MEDIDO` porque no había
  instrumento; el instrumento llegó después y la campaña quedó para el 729. Un
  `NO_MEDIDO` declarado evitó un PASS falso.
- **Un ciclo puede tener el entregable completo y el veredicto vencido**: `C19-C`
  cerró sus tres huecos y `C19-R` sigue sin el veredicto posterior al 701, que es
  trabajo documental, no física.
- **La evidencia nueva crea deuda nueva**: la matriz de persistencia no se repitió
  después del 724/725, el `pre19-matriz.csv` sumó una fila vencida (`N-05`) y el
  dossier de decisiones no se reconcilió con `DECISIONES-APROBADAS-02DIC.md`.
- Un `TODO.md` con ítems abiertos no significa árbol cerrado: cuatro filas
  abiertas conviven con quince frentes reales sin fila (deuda `T-N*`,
  `INTERMITENTE-C18`, cifras vencidas y la matriz sin repetir).
