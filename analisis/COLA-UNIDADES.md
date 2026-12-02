# Cola de unidades

Orden de trabajo del padre. **Una unidad es un frente con 2 a 4 ítems del mismo
archivo o de archivos que nadie más está tocando.** La razón está medida: un
agente tarda minutos en leer y pensar, y la máquina tarda segundos en compilar y
verificar. Amortizar la lectura es lo único que mueve el ritmo. (Con worktrees lo
que choca no es el archivo sino el tramo: ver la nota de la regla 1.)

## Reglas de la cola

1. **Un frente por agente.** Cada unidad vive en su propio worktree y su propia
   rama. Si dos unidades necesitan el mismo archivo, van en la misma unidad o en
   tandas distintas. Nunca en paralelo.
   - _Obsoleta 29/11/2026:_ «si dos unidades necesitan **el mismo archivo** van en
     tandas distintas». Con worktrees cada unidad tiene su copia del archivo y
     escribe sin ver a la otra; lo que sigue prohibido es que dos unidades en
     vuelo toquen **el mismo tramo**. Ese choque aparece en el merge, y
     `tools/integrar.ps1` **no resuelve conflictos**: para y deja el árbol para el
     padre (`integrar.ps1:19-20`, `:139-144`).
2. **Documentación no es unidad.** Los agentes dejan un fragmento en
   `analisis/cambios/` y el padre lo aplica en **una pasada** con
   `tools/aplicar-cambios.ps1` al cerrar la tanda. Formato y motivo:
   `CONTRATO-HANDOFF.md:57-73`.
3. **Cada ítem de la cola trae sus coordenadas**: archivo, línea, y qué aserción
   falta. Un agente que tiene que buscar cuesta el doble.
4. **Máximo cinco en vuelo.** Con más, el padre se convierte en el cuello de
   botella.
   - _Obsoleta 29/11/2026:_ «…y los conflictos aparecen». Los conflictos ya no
     nacen de escribir: nacen en el merge, y el padre integra de a una unidad. El
     límite de cinco se mantiene, pero por lectura de informes, no por conflictos.
5. **La unidad no usa `git`.** No agrega, no commitea, no mergea, no borra ramas
   ni worktrees. El worktree lo crea `tools/nueva-unidad.ps1` y lo integra
   `tools/integrar.ps1`, que es del padre (`nueva-unidad.ps1:74-77`). Motivo: el
   commit se armaba con `git add -A`, que arrastra todo lo que haya en el worktree
   —de ahí que el script exija rutas explícitas (`integrar.ps1:15`)—, y un
   `checkout --theirs` en un conflicto **revirtió dos arreglos** (`integrar.ps1:20`).
6. **La superficie no es una valla para el mismo frente.** Si cerrar la unidad
   exige tocar otro archivo de `src/`, `game/Scripts/`, `tests/`, `docs/` o
   `analisis/`, se hace y se declara en `files_changed`. Se pregunta **sólo** si el
   cambio altera la física o el balance de una mecánica que el ítem no nombra, toca
   datos guardados, borra o cambia API pública que consume `game/`, o cruza a un
   repositorio o herramienta externa (`CONTRATO-HANDOFF.md:38-55`).
7. **El informe es parte de la unidad**: máximo 200 palabras de prosa y un bloque de
   evidencia con líneas literales. El costo de una unidad es leer su informe
   (`CONTRATO-HANDOFF.md:6-36`).

## Herramientas

Todo lo que sigue vive en `tools/`. El padre es el único que integra (`integrar.ps1:8`)
y el único que cierra la tanda (`RECETA-UNIDAD.md:78`); la unidad no toca `git` ni
escribe cifras a mano.

| Comando | Qué problema resuelve | Error previo que lo hizo nacer |
|---|---|---|
| `pwsh tools/nueva-unidad.ps1 <nombre> -Item <n>` | Crea el worktree en `<repo>-worktrees\ors-<nombre>`, la rama `feat/<nombre>` y el índice de CodeGraph, e imprime la receta del subagente (`nueva-unidad.ps1:41-77`). | Dos pasos manuales idénticos en cada unidad, y agentes que encadenaban `grep` + lecturas en un worktree sin índice (`nueva-unidad.ps1:7-9`). |
| `pwsh tools/integrar.ps1 -Ruta <wt> -Rama <rama> -Mensaje <asunto> -Archivos a.cs,b.cs` | Commit con rutas **explícitas**, `merge --no-ff`, borrado de worktree y rama (`integrar.ps1:10-21`). | El commit se armaba con `git add -A`, que arrastra todo lo que haya en el worktree —de ahí que el script prohíba `-A` (`integrar.ps1:20`)—, y un `checkout --theirs` en un conflicto **revirtió dos arreglos** (`integrar.ps1:20`); por eso, ante conflicto, el script para en vez de resolver (`:97-102`). |
| `pwsh tools/aplicar-cambios.ps1 [-Simular]` | Aplica en una sola pasada todos los fragmentos de `analisis/cambios/`, con `antes` **literal**; si `antes` no aparece, no aplica nada (`aplicar-cambios.ps1:16-19`). | El mismo documento se editó **seis veces en un día** porque cada unidad lo invalidaba (`CONTRATO-HANDOFF.md:71-73`), y una segunda corrida **duplicaba** la viñeta de `ficha_deltav` hasta que se agregó la comprobación de `despues` (`TODO.md` ítem 282; `aplicar-cambios.ps1:31-40`). |
| `pwsh tools/verify.ps1` (`-SoloNucleo`, `-SinEscenas`, `-ListarEscenas`, `-Perfil`, `-RutaGodot`) | Verificación completa: build, suite y autotests de escena, con 120 s por escena; decide por código de salida (`verify.ps1:72-74`, `:359-392`). | La secuencia estaba copiada a mano en `TODO.md` y costó **procesos colgados y cifras desactualizadas** (`verify.ps1:14-16`); además el salteo silencioso por falta de Godot convertía «no pude probar» en «todo pasó» (`verify.ps1:349-354`). |
| `pwsh tools/cerrar.ps1 [-SinEscenas]` | Build + suite + conteo por suite + reescritura de las cifras de once documentos + índice de auditorías + escenas, en una llamada, e imprime `casos=N suites=N escenas=N` (`cerrar.ps1:10-13`, `:380-390`). | Entre cuatro y seis llamadas del padre por tanda repitiendo cinco pasos a mano, y cifras que envejecían sin que nadie lo notara (`TODO.md` ítems 222, 256 y 293). |
| `pwsh tools/cobertura-mutacion.ps1 [-Actualizar]` | Cruza los informes `analisis/PRUEBAS-DIENTES*.md` contra `--list-tests` y lista suites y pruebas auditadas, los huecos declarados y las filas que no pudo resolver (`cobertura-mutacion.ps1:4-35`). | Un glob con guion antes del asterisco dejaba afuera `PRUEBAS-DIENTES.md`, y dos suites auditadas ahí aparecían como sin auditar (`cobertura-mutacion.ps1:7-10`). |

### Qué hace `-?` de verdad

Observado el 29/11/2026 en este worktree:

- `nueva-unidad.ps1 -?`, `integrar.ps1 -?`, `verify.ps1 -?` y
  `cobertura-mutacion.ps1 -?` imprimen **sólo la línea de sintaxis** de parámetros y
  salen con 0. El detalle de cada parámetro está en el bloque `.PARAMETER` del
  propio archivo.
- `aplicar-cambios.ps1 -?` y `cerrar.ps1 -?` **no saludan: ejecutan**. No tienen un
  bloque de ayuda que PowerShell reconozca, así que el `-?` se ignora y el script
  corre. Medido: `aplicar-cambios.ps1 -?` aplicó («sin fragmentos pendientes.») y
  `cerrar.ps1 -?` corrió el cierre completo, build y suite incluidos. Para leer sus
  parámetros, abrir el `param`. **No uses `-?` en esos dos para averiguar la
  firma.**

### Índice de CodeGraph por worktree

Cada worktree tiene su propio `.codegraph/` y lo crea `nueva-unidad.ps1:53-61`;
`-SinCodeGraph` lo evita. El índice de otro checkout no sirve: el root y los bytes
indexados son de esa copia.

Conviene cuando la unidad **tiene que buscar** —varios archivos, una pregunta de
flujo, el impacto de un cambio—: una sola llamada
`codegraph_explore(query, projectPath)` devuelve el código verbatim, la ruta de
llamadas y el blast radius, en vez de `grep` + lecturas encadenadas
(`analisis/RECETA-UNIDAD.md:13-24`). No conviene cuando la unidad ya trae
coordenadas de una línea: ahí `-SinCodeGraph` ahorra el índice. Inicializar tarda
unos 8 s (`RECETA-UNIDAD.md:24`).

### El verificador de escenas decide por texto, no por código

`tools/verify.ps1` **ya no** decide por código de salida: el patrón
`$patronLineaError` (`verify.ps1:114`) reconoce `ERROR:`, `USER ERROR:` y
`SCRIPT ERROR:` en stdout y en stderr, y `Get-EstadoCorrida` (`verify.ps1:503`)
marca la corrida `FALLIDO` en cuanto aparece una. Una escena que registra `ERROR:`
y sale con 0 es **roja**. Es el ítem 313 de `TODO.md:446`, **cerrado**. Lo mismo
vale para una fuga de recursos: `WARNING:... were leaked` (`verify.ps1:127`)
también es rojo aunque el código de salida sea 0.

No queda deuda de veredicto ni de lectura: el texto completo de cada línea de
error se imprime antes del resumen y `Get-ResumenError` (`verify.ps1:467-474`)
sólo recorta la que va en la tabla.

## Medido el 29/11/2026

| Operación | Tiempo |
|---|---:|
| `dotnet build Ors.slnx` | 2,4 s |
| `dotnet build tests/…` | 1,4 s |
| `dotnet build game/…` | 1,4 s |
| `dotnet test --no-build` (632) | 2,4 s |
| `tools/verify.ps1` completo | 26,5 s |
| Una escena de Godot | 0,5 s |

_Obsoleta 29/11/2026:_ la cifra `632` de la fila de `dotnet test --no-build`. El
runner da **702 casos en 97 suites** (`tools/cerrar.ps1` imprime
`casos=702 suites=97`). El tiempo sigue valiendo como orden de magnitud. Las cifras
no se escriben a mano: las imprime `tools/cerrar.ps1`.

Conclusión: la máquina no es el límite. El límite es cuánto tarda un agente en
entender la unidad, y cuánto tarda el padre en leer su informe.

## Política desde el 29/11/2026 (tarde): de auditorías a producto

La auditoría por mutación **convergió**. Tasa de mordida por tanda, en orden:

`text
3/5  3/5  5/5  2/5  4/5  5/5  4/5  5/5  5/5  5/5  5/5  5/5
`

Las últimas seis tandas muerden casi todo: el código que queda **no está ciego**.
Seguir auditando prueba por prueba tiene **rendimiento decreciente**.

Regla de la cola, desde ahora:

1. **Se audita sólo lo que el índice marca `no muerde` o `diente corto`.** Ese es
   el trabajo pendiente real: hoy son ~31 filas, listadas por el script.
   (29/11/2026: `tools/cobertura-mutacion.ps1` imprime **39** huecos — 9 `diente
   corto`, 23 `no muerde`, 7 `sin clasificar`. La cifra la dicta el script; este
   documento sólo la cita.)
2. **El resto de la capacidad va a producto**: cablear lo que el núcleo ya soporta
   y el jugador no alcanza, cerrar límites declarados en `CHANGELOG.md` y
   `ESTADO.md`, y corregir defectos que aparecen al revisar el cableado.
3. **Cada unidad sigue naciendo de una deuda escrita** (`TODO.md`,
   `CHANGELOG.md`, un informe de auditoría). No se inventan funciones.

Motivo: una prueba que ya muerde no mejora el juego; una mecánica que el jugador
no puede usar, sí.

## Ciclo aprobado (29/11/2026)

El usuario aprobó la auditoría de metodología con estas correcciones. Son **reglas de
operación**, no capas nuevas: no agregan herramientas ni documentos.

0. **Nunca integrar con `git diff master rama`.** Si `master` avanzó después de que
   la rama nació, ese diff **incluye la reversión** de todo lo que la rama no tiene,
   y `git apply --3way` la aplica como si fuera un cambio. Se usa
   `git diff $(git merge-base master rama) rama`. Costó tres unidades borradas
   (ítems 371 y 372): las tablas de vista, de nodo y de paracaídas, y sus secciones
   del mixed test — **el build y el test siguieron verdes porque la prueba se fue
   con el código**.

1. **Se mantiene** ODD, TDD, worktrees, cobertura de alcance, TODO.md y la verificación
   de cableado (quién llama a lo nuevo fuera de las pruebas).
2. **KISS y YAGNI son permanentes.** Si una unidad se puede cerrar con una línea y una
   prueba, no se diseña nada más. Nada se implementa «por si acaso».
3. **Paralelismo por dependencias, no por número.** Hasta cinco en vuelo; se baja sólo
   cuando dos unidades escriben el **mismo tramo** (mismo archivo y misma zona), porque
   ese choque aparece en el merge. Con cinco unidades disjuntas, cinco.
4. **Documentación congelada.** No hay unidades cuyo único trabajo sea corregir citas,
   cifras o tablas. Las cifras las regenera cerrar.ps1; una cita se corrige **cuando
   se usa para decidir**. Un documento nuevo se crea sólo si sostiene una decisión.
5. **Integración por tandas, con trazabilidad por unidad.** Cada unidad conserva su
   commit con rutas explícitas y su línea en TODO.md; el merge y el cerrar.ps1 van
   **una vez por tanda**, no por unidad.
6. **RDD se conserva.** El transporte nativo falla en este clon, así que la revisión
   independiente se hace con un **revisor fresco** sobre el diff, proporcional al riesgo:
   física, persistencia, API pública o Main.cs → revisión; cambio local con prueba que
   muerde → la prueba es la revisión.
7. **Auditoría por criticidad, no por cantidad.** Se audita por mutación la lógica que
   puede fallar en silencio (física, persistencia, economía, estado del vuelo). No se
   audita una suite de dos casos que sólo monta una fixture.
8. **Propiedades físicas con semilla fija** allí donde el dominio es continuo y los
   ejemplos no alcanzan: ConicOrbit (nunca NaN, cerradas conservan energía) es el
   primer caso. Tolerancias justificadas con la cuenta, nunca elegidas por gusto.
9. **Pruebas visuales selectivas sin infraestructura nueva**: las escenas que ya miden
   píxeles (--system-test, --hud-test, --design-test) son esa capa. Se agrega una
   cuando aparezca un defecto visual real, no antes.
10. **Selectivas durante el desarrollo, integrales en la integración.** Antes de optimizar
    una prueba se **mide** su duración; el número decide, no la intuición.
11. **Sin herramientas nuevas** hasta demostrar que las actuales no alcanzan (cola.ps1
    queda descartado por eso).
12. **TODO.md y el panel nativo de OpenCode se mantienen sincronizados**: cada unidad
    que arranca o cierra se refleja en los dos.
13. **Medición de tres tandas comparables**, una línea por tanda:

    | tanda | unidades/h | tokens/u | integración | pruebas | conflictos | regresiones | espera de agentes |
    |---|---|---|---|---|---|---|---|

    Los tokens se registran sólo si el runtime los expone; si no, la celda dice 
/d y no
    se estima. **No se usa el número de commits ni el de documentos como productividad.**

### Activación automática cada 6 minutos

El ciclo se dispara solo cada 6 minutos. Cada activación **continúa** el estado; nunca
reinicia el desarrollo.

- **Primero el estado, después la acción**: git worktree list y el TODO.md abierto.
  Si un agente ya trabaja un ítem, **no se relanza ni se duplica**.
- **Una sola activación a la vez**: si el detector encuentra un merge en curso o el
  árbol con conflictos, se termina eso y no se abre nada nuevo.
- **Integrar sin esperar a los cinco**: una unidad terminada se mergea aunque las otras
  cuatro sigan. Las validaciones van **proporcionales al riesgo** del archivo tocado.
- **Reponer sólo huecos reales**: hasta cinco, según dependencias; si dos unidades
  escriben el mismo tramo, se baja el número en esa tanda.
- **Sin releer lo que ya está**: el contexto persistente (TODO.md, informes, este
  documento) se usa tal cual; se lee el archivo sólo cuando se va a editar.
- **La medición es por tanda completada**, no por activación: tres tandas comparables
  antes de sacar conclusiones, con las siete métricas de la regla 13. Una activación que
  no cerró nada **no se mide**.
- **Prioridad**: funcionalidad jugable, cobertura de alcance y defectos reales, en ese orden.

- **Cola vacía y auditorías agotadas: la activación reporta y no abre nada.** Cuando
  `TODO.md` no tiene ítems abiertos, `cobertura-mutacion.ps1` da **0 huecos**,
  las suites están **todas auditadas** y los barridos de coherencia (cifras del
  README, citas de código borrado, tablas sin escena) no encuentran deuda, **no se
  inventa la unidad siguiente**. La activación informa el estado y espera una de
  estas tres cosas: una **decisión de alcance** del propietario, una **ventana de
  máquina** para lo que exige medir, o un **defecto nuevo** medido. Escribir una
  unidad para que la tabla se vea llena **es el antipatrón** que esta regla evita.
  Medido el 30/11/2026: catorce activaciones seguidas sin deuda, con el proyecto en
  817 pruebas, 107/107 suites auditadas y 0 huecos.

---

## Ciclo maestro C01-C12 (30/11/2026)

Amplía el ciclo aprobado; **no lo reemplaza** ni crea herramientas nuevas. Cada ciclo
declara **qué evidencia lo cierra** y **dónde vive esa evidencia**, para que el cierre
no dependa de la memoria de un agente.

| Ciclo | Qué comprueba | Evidencia de cierre |
|---|---|---|
| **C01** Inventario y cobertura | funcionalidad ausente, parcial o sin verificar | `TODO.md`, `analisis/la referencia-*.md`, `tools/cobertura-mutacion.ps1` |
| **C02** Arquitectura y diseño | responsabilidades, duplicaciones, estados | `analisis/HUERFANOS*.md`, revisión independiente |
| **C03** Implementación funcional | lo comprometido, completo | unidades integradas con su `dotnet test` |
| **C04** Paridad con la referencia | parámetros, piezas, mecánicas |
| **C05** Cableado funcional | llamador real y acceso desde el juego | barridos `Apply*Key`, `CanWarpAtAltitude`, idioma: **el patrón que más defectos dio** |
| **C06** Física y precisión | gravedad, órbitas, conservación | pruebas de propiedades y mutation del núcleo |
| **C07** Calidad y pruebas | regresiones, pruebas sin dientes | `PRUEBAS-DIENTES-*.md`, 0 huecos abiertos |
| **C08** Diseño visual y jugabilidad | escenas reales, HUD, menús, legibilidad | `tools/verify.ps1` (26 escenas), `HUDTEST`, `MENUTEST` |
| **C09** Rendimiento | FPS, memoria, tiempos | `--perf-test` con `digest`; mediciones **sin carga ajena** (`TIEMPOS-TANDA.md`) |
| **C10** Robustez y persistencia | guardado, carga, datos inválidos | `SAVETEST`, `FLEETTEST`, `REVERTTEST`, pruebas de persistencia |
| **C11** Auditoría independiente | revisión con contexto fresco | revisores que no escribieron el código; `REVIEW` por riesgo |
| **C12** Aceptación final | candidato integrado | build limpio, suite, las 26 escenas, recorrido real, revisión |

Reglas de operación que se suman (sin quitar ninguna de las anteriores):

1. **Paralelismo útil, no decorativo**: hasta cinco subagentes, **reponiendo** capacidad
   cuando una unidad termina. **Un worktree no es un agente**: se comprueba el estado real
   y también las unidades **terminadas sin commit**.
2. **Nunca dos escritores en los mismos archivos**; el padre reserva capacidad para
   revisiones independientes.
3. **Prioridad**: funcionalidad jugable y defectos reales por delante de documentación y
   estadísticas. **No se inventan unidades para ocupar agentes.**
4. **Cierre por ciclos**: un ciclo se cierra **con evidencia**, no con una afirmación. Una
   comprobación que no se pudo ejecutar se registra **pendiente**, nunca superada.
5. **C12 detiene la automatización** cuando los doce ciclos tengan evidencia válida para
   el candidato final. Hasta entonces, el ciclo continúa.

Estado de los doce al 30/11/2026, con lo medido hasta ahora:

| Ciclo | Estado | Nota |
|---|---|---|
| C01 | cerrado | inventario medido y **sus 12 unidades ejecutadas y cerradas** (440-452): vista de sistema con la flota, semilla elegible, color con autoria, cardan con tecla, los dos grupos de fisica y el ingles a medias |
| C02 | cerrado | arquitectura auditada en tres pasadas (`ARQUITECTURA-431.md`, `REVISION-455.md`, `REVISION-466.md`) y **todos los defectos medidos corregidos** (437, 438, 458, 459, 464, 470, 472, 473, 476, 481, 482, 495) |
| C03 | cerrado | cobertura funcional medida y **cerrada dentro de su alcance**: lo que queda son las **carencias de producto de C04**, que no son de este ciclo |
| C04 | cerrado | paridad censada y **con destino medido** (`C04-CIERRE.md`, ítem 547): sandbox (536), hub (540), etiquetas del mapa (516) y eventos (517) cerrados por ítem; **seis filas declaradas fuera de alcance** con su razón; las dos documentales hechas (549). `Landmark` y `flatZone` siguen en cero **porque no se implementan**, no porque nadie las midiera de carrera, etiquetas del mapa y zonas planas |
| C05 | cerrado | barrido de cableado (`ARQUITECTURA-431.md`) con sus dos defectos corregidos, y las deudas de forma cerradas en 475, 477, 487 y 506 |
| C06 | cerrado | fisica alineada con cifras de la referencia (392, 393, 401, 403); signo del cardan corregido y verificado en cuatro montajes (452, 456) |
| C07 | cerrado | **126/126 suites auditadas**, 0 huecos abiertos y **1049 casos**; cada tanda deja su informe de filas (el 522 cerro la que abrio el 517) |
| C08 | cerrado | **recorrido real en cuatro pasadas de ventana** (`C08-VENTANA-RESULTADO.md`): 16 filas con veredicto y captura; V8, V3, V4, V13 y el aterrizaje aprobados tras 563, 544, 543/555/572 y 562; el vacío de bitácora se declara **no ejecutado** por inalcanzable y lo cubre `HUDTEST ingles_vuelo`
| C09 | cerrado | `TIEMPOS-TANDA.md` medido en reposo |
| C10 | cerrado | persistencia re-verificada (`PERSISTENCIA-434.md`) con sus defectos corregidos (439, 449, 473, 494, 502, 510): version 4 de partida, 2 de plano y una sola de flota |
| C11 | cerrado | **seis pasadas independientes** entregadas (`REVISION-455/466/479/488/501/509.md`); la ultima dio **0 defectos** y sus deudas estan cerradas |
| C12 | cerrado | **aceptacion integral por criterios** (`C12-ACEPTACION.md`, ítem 577): 20 de 20 filas aprobadas; build limpio, `1080` casos, `27` escenas, **`129 / 129` suites auditadas y `0` huecos** (ítem 576), recorrido real de las 16 filas en cuatro pasadas de ventana, nueve revisiones independientes y el 173 sin publicar

### Paralelismo obligatorio (30/11/2026, tarde)

La ocupación objetivo es **cinco subagentes simultáneos**. Una cola `TODO.md` vacía
**no** es aceptación integral: los ciclos **C01-C12 pendientes son trabajo disponible**
de investigación, auditoría, validación y aceptación.

- **Con menos de cinco unidades de implementación**, la capacidad restante se ocupa con
  auditorías de los ciclos pendientes, investigación de carencias, paridad, arquitectura,
  cableado, interfaz y jugabilidad, revisión independiente y preparación de la aceptación.
- **Nunca se inventan defectos ni funcionalidades** para ocupar plazas, y **no se repiten
  auditorías válidas sobre código que no cambió**: se audita lo que cambió desde la última
  pasada (hoy: HUD, editor, enums del núcleo, guardado y teclas).
- **Las auditorías son de solo lectura** y corren sobre una **referencia identificada**
  (el `HEAD` del momento). Si encuentran una carencia real, **se registra como unidad en
  `TODO.md`** con su criterio de aceptación; no se corrige dentro de la auditoría.
- **Reposición inmediata**: al volver un agente se valida su devolución y se le asigna el
  siguiente trabajo independiente **en la misma activación**; no se espera el cierre de la
  tanda.
- **Sin colisión**: un archivo, un escritor. `Localization.cs` es el punto de encuentro
  de toda la traducción y por eso **se serializa**.
- **Si no se llega a cinco**, la respuesta dice **cuántos hay, qué impide ocupar el resto,
  qué ciclo lo desbloquearía y qué decisión falta**. La ausencia de ítems abiertos **no**
  es motivo de inactividad mientras queden criterios de aceptación sin verificar.
- **Prioridad**: funcionalidad, jugabilidad, estabilidad y aceptación real **por delante**
  de comentarios, cifras y documentación.

### Verificación de extremo a extremo (obligatoria, 30/11/2026)

**Una funcionalidad no está terminada porque exista su código o pase pruebas
aisladas.** Cada unidad declara, y el cierre comprueba, **los siete puntos**:

| # | Punto | Cómo se demuestra |
|---|---|---|
| 1 | **Configuración y datos** | el dato existe, tiene valor por defecto y validación |
| 2 | **Lógica** | la regla vive en el núcleo, con su prueba |
| 3 | **Conexión con consumidores** | alguien **fuera de las pruebas** la llama |
| 4 | **Acceso por controles o interfaz** | hay tecla, botón o ajuste que la alcanza |
| 5 | **Efecto real en el juego** | una **escena** lo mide con una cifra |
| 6 | **Persistencia y recuperación** | si el estado sobrevive, se guarda y se relee; y si no sobrevive, está declarado |
| 7 | **Prueba del recorrido completo** | una sola prueba recorre del 1 al 6, o el tramo que falte está declarado |

**Reglas de aplicación:**
- **El punto que falte se declara, no se supone.** «Sin acceso por tecla» es un veredicto
  válido; «parece que sí» no lo es.
- **Un patrón repetido se corrige agrupado**, no de a una tecla: si cuatro funciones
  comparten la misma falta de puerta, **una unidad** las cubre.
- **CodeGraph** para encontrar el patrón en el resto del proyecto: miembros con lector sólo
  en pruebas, datos que se guardan y nadie lee, ajustes que se imprimen y no se aplican.
- **No se repiten auditorías válidas**: se revisa lo que cambió desde la última pasada.
- **No se genera documentación nueva**: el veredicto va en el informe del ciclo que
  corresponda, y las correcciones en unidades de TODO.md.
### Cierre en paralelo (01/12/2026, madrugada)

**La fase final no se serializa por la ultima unidad de implementacion.** Con C01-C12 en
cierre, la capacidad libre se ocupa con comprobaciones independientes del mismo ciclo:

- **Paridad pendiente**: las carencias de C04 que **no exigen decision de producto**.
- **Preparacion de las verificaciones visuales de C08**: el **que** se va a mirar, **con que
  comando** y **que cuenta como aprobado**, sin simular la ventana.
- **Vigencia de las evidencias**: cifras, citas y afirmaciones de los documentos contra el
  arbol de hoy.
- **Aceptacion parcial de C12**: cada criterio que **no** depende de la ventana se verifica
  ya; el resto se declara con su dependencia.
- **Regresiones de los ultimos cambios**: lo integrado en la tanda contra su propia
  evidencia.

**Reglas de esta fase:**
- **Una comprobacion pendiente no bloquea el ciclo entero**: C12 cierra por criterios, no
  por lotes.
- **No se repite una auditoria valida ni se toca la unidad de implementacion en curso.**
- **Cada plaza libre sin trabajo independiente se justifica por separado**, con el motivo
  concreto y no con «no hay nada».
## Plazas y reservas (01/12/2026, supervisor de 5 minutos)

La automatización `ORS - supervisor unico (5 min)` trabaja con **cinco plazas**. El
estado de cada plaza vive acá y se reescribe en cada pasada, para que una
interrupción no deje reservas fantasma.

| plaza | unidad | rama / worktree | superficie reservada | estado |
| --- | --- | --- | --- | --- |
| 1 | 578 | `feat/c00a-inventario` · `ors-c00a-inventario` | `analisis/c00a/` (seis entregables) | en curso, leyendo |
| 2 | 579 | `feat/item-173` · `ors-item-173` | `analisis/173-ANALISIS.md` | en curso, leyendo |
| 3 | bloqueada | — | — | **C13-C15 no se reservan hasta aceptar C00-A** (puerta del plan) |
| 4 | bloqueada | — | — | idem |
| 5 | bloqueada | — | — | idem |

**Ultima pasada: 01/12/2026 14:52.** Activos 2/5 · lanzados 0 · plazas libres 3,
**bloqueadas por la puerta del inventario**, no por falta de trabajo. Fase 2 abierta
con la referencia estable en el tag `fase-c01-c12` (`6c07618`).

**Reglas de la pasada**

1. Se comprueba el estado real de los cinco subagentes por artefacto en disco
   (`git -C <worktree> status --porcelain` y la marca de tiempo del último archivo).
   **Un agente sin escritura ni compilación durante 30 minutos se trata como
   caído**: se retira su worktree y se relanza la unidad (pasó con 543 y 544).
2. Toda deuda con fila en `TODO.md` y superficie libre se lanza en la misma
   pasada, sin esperar a la siguiente.
3. **Nunca dos escritores sobre el mismo archivo.** Si la única deuda libre choca
   con una superficie reservada, la plaza queda vacía y se registra el motivo.
4. Las verificaciones y auditorías de solo lectura que no dependen de un bloqueo
   se adelantan aunque el ciclo no haya cerrado.
5. **No se crean tareas artificiales para ocupar plazas.**
6. Al liberarse una plaza, la reposición ocurre en esa misma activación.

**Formato del informe**: subagentes activos (X/5), tareas disponibles, agentes
lanzados, plazas libres con su motivo, y bloqueos con la acción correctiva.
## Pausa del supervisor (01/12/2026, 13:55)

**Los doce ciclos C01-C12 estan cerrados con evidencia.** El supervisor unico de
cinco minutos (`aut_23178bef3001BabKtXJMejhDdp`) queda **pausado**: su propia
regla lo ordena cuando el ciclo maestro termina.

Lo que sostiene el cierre, medido hoy sobre `master`:

| comprobacion | linea |
| --- | --- |
| build | `[verde] build OK (codigo 0)` |
| suite | `Correctas! - Con error: 0, Superado: 1080, Omitido: 0, Total: 1080` |
| escenas | `[verde] verificacion COMPLETA en verde: build, suite y 27 verificaciones de escena.` |
| cobertura | `suites con auditoria: 129 / 129`, `suites sin auditoria: 0`, `Huecos abiertos (0)` |
| recorrido real | 16 filas `V1`-`V16` con veredicto y captura en cuatro pasadas de ventana |
| revision independiente | diez informes `REVISION-*`; la novena (`553`) encontro un defecto de puerta, corregido en el `557` |
| pendientes | `TODO.md` sin filas abiertas; el item 173 sigue aplazado y **no se publico nada** |

**Para reanudar**: descomentar el objetivo de la segunda etapa (C13-C18 del
paquete V2) y reactivar la automatizacion. Los dos primeros pasos no dependen de
nadie: `C13` revision adversarial y `C14` pruebas de propiedades ya tienen su
marco en `REVISION-553.md` y en las suites de propiedades existentes.
## Fase 2 cerrada: C13-C18 (01/12/2026, 21:10)

**Los seis ciclos adversariales estan cerrados con aceptacion independiente.** El
cuarto auditor (`614`, sobre `85d5ae0`) dio **aprobado**: el criterio de C18
—ningun P0/P1 confirmado y abierto— **se cumple**.

| ciclo | que dejo | evidencia |
| --- | --- | --- |
| **C00-A** | inventario de calidad, 44 riesgos, 18 propiedades, 46 tareas | `analisis/c00a/`; aceptado con reservas por `580` |
| **C13** | 22 hallazgos (3 P0, 4 P1) y 7 confirmaciones | `analisis/C13-REVISION.md` |
| **C14** | 25 propiedades con oraculo independiente | `analisis/cambios/c14-propiedades.md` |
| **C15** | 7 defectos reales en los diez lectores | `analisis/cambios/C15-fuzzing.md` |
| **C16** | 30 filas de mutacion y el paso de fisica con testigo | `analisis/PRUEBAS-DIENTES-C16.md` |
| **C17** | los P0 y P1 corregidos; tres decisiones del propietario declaradas | items 584-607 |
| **C18** | cuatro aceptaciones; la cuarta aprobada | `C18/18BIS/C18TER/C18QUATER-VALIDACION.md` |

**Lo que sostiene el cierre, medido en `b175fbb`**: **1174 casos, 0 omitidas, 155
suites, 28 escenas, `155/155` suites auditadas, `470/1174` pruebas (40,0 %), 797
filas, 0 huecos**, arbol limpio y **nada publicado**.

**Lo que NO esta cerrado y por que**:

- **Decisiones del propietario, no defectos**: `R20` (politica de versiones),
  `R32` (pruebas de la capa de juego), `R09` (las doce divergencias de piezas),
  `R25/R18` y los bloqueos `R34`/`R35`/`R44`, que dependen de las anteriores.
- **Huecos de cobertura declarados**: `R16`, `R21`, `R36` (mitad hecha, sin
  comportamiento incorrecto observado) y el diente corto del item **615**.
- **El item 173 sigue aplazado** y **no se publico nada**: ni etiquetas, ni
  ramas remotas, ni archivos fuera del arbol.

**La automatizacion de cinco minutos queda PAUSADA**: su regla la detiene cuando
el ciclo termina y no hay trabajo elegible sin decision del propietario.
## Reglas de supervision (01/12/2026, fase V3.2)

Corrigen el mecanismo, que contaba como activo lo que solo estaba reservado.

1. **Estado primario: las sesiones.** El registro de subagentes lanzados, las
   notificaciones de resultado y las sesiones que el runtime exponga son la
   fuente principal. El disco es complementario.
2. **Seis estados nominales**: activo, terminado, cancelado, bloqueado, perdido,
   no confirmado. **«Sin resultado» no es «perdido»**; es no confirmado.
3. **Procesos, escrituras y compilaciones son evidencia complementaria**, no
   requisito: hay trabajo que se hace leyendo y pensando.
4. **A los 15 minutos sin actividad visible se inicia una comprobacion, no una
   cancelacion**: primero se pregunta al subagente por su estado.
5. **No se borra rama ni worktree** hasta confirmar que la sesion termino y que
   no queda trabajo recuperable. Primero el diff; si hay algo util, se integra o
   se rebasa.
6. **Un solo supervisor activo**: `automation.list` debe devolver exactamente
   una automatizacion en estado activo.
7. **Reasignacion inmediata** de cada plaza libre con un candidato compatible.
   Una plaza no cuenta como activa por estar reservada.

**Caso que las origino**: los items 632 y 633 se dieron por vivos durante 15
minutos por cuatro procesos `dotnet` que eran de otras sesiones; ninguno habia
escrito ni compilado. Se retiraron sin trabajo que perder, porque nunca
escribieron.
## Reglas de paralelismo (01/12/2026, fase V3.2)

Sustituyen el bloqueo por ciclo completo. Una puerta pendiente no detiene el
ciclo entero: detiene solo las tareas que de ella dependen.

1. **Dependencias por tarea, no por ciclo.** Cada tarea declara que necesita
   (`depende_de`). Una tarea sin dependencia satisfecha puede correr aunque su
   ciclo este esperando una puerta.
2. **Seis tipos de tarea, con permiso distinto:**
   - **preparacion** e **investigacion**: solo lectura o documentos nuevos;
     **se pueden adelantar** de cualquier ciclo posterior.
   - **implementacion** y **ejecucion**: exigen sus requisitos previos
     satisfechos; se adelantan solo si no tocan codigo calificante.
   - **integracion** y **aceptacion**: **nunca** se adelantan; exigen la puerta.
3. **El trabajo adelantado nace `NO CALIFICANTE`.** Se marca en el documento y
   en `TODO.md`; **no cuenta como puerta pasada** y **se revalida** cuando su
   dependencia se aprueba.
4. **Nunca se integra ni se aprueba** algo cuyos requisitos previos no esten
   satisfechos, aunque el artefacto exista y compile.
5. **Aislamiento**: cada unidad en su worktree; **reserva exclusiva de archivos**
   (un archivo, un escritor). Antes de lanzar se comprueba que dos unidades no
   comparten archivo.
6. **Hasta cinco subagentes** siempre que haya trabajo util y compatible.
   **Una plaza reservada no es una plaza activa**: lo es solo si hay sesion
   lanzada con estado `activo`.
7. **Cada plaza libre dispara una busqueda en todos los ciclos pendientes**, no
   solo en el actual. Si no hay candidato compatible, la plaza queda vacia y se
   dice por que.
8. **No se tocan los criterios de aceptacion** para justificar paralelismo, y no
   se crean tareas artificiales para llenar plazas.

**Caso que las origino**: con `635` corrigiendo PRE19, cuatro plazas quedaron
vacias porque C19-C23 "dependian de la puerta". Las cuatro preparaciones
`636`-`639` (campanas de fisica, protocolo de rendimiento, matriz de fallo y
guion visual) no dependen de ella: son documentos de especificacion. Se
adelantaron marcadas `NO CALIFICANTE` y se revalidaran con `PRE19-R` aprobado.
## Metodologia de maxima productividad (01/12/2026, fase V3.2)

Complementa las reglas de supervision y las de paralelismo. No relaja ningun
requisito del paquete: cambia como se reparte el trabajo, no que se acepta.

### 1. Paralelismo dinamico
- Hasta **cinco subagentes activos** con trabajo util; una plaza vacia con
  candidato compatible es un defecto de coordinacion.
- La busqueda de candidatos recorre **todos los ciclos pendientes** cada vez que
  se libera una plaza, no solo el ciclo en curso.
- Se prioriza la tarea que **desbloquea mas desarrollos**; una preparacion que
  habilita tres unidades vale mas que una que no habilita ninguna.
- El trabajo independiente se adelanta respetando las puertas de validacion.
- **Reasignacion inmediata**: se lanza en la misma pasada, no en la siguiente.

### 2. Optimizacion de tareas
- **Dividir** una unidad grande en entregas independientes cuando cada una tenga
  su verificacion propia y no compartan archivo.
- **Agrupar** tareas pequenas que comparten archivos, contexto o pruebas: cuatro
  correcciones sobre los mismos dos archivos son **una** unidad, no cuatro.
- **Nunca el mismo analisis a dos agentes**, salvo revision independiente
  exigida por el paquete (un revisor no puede haber escrito lo que revisa).
- A cada agente se le entrega **solo** el contexto, los archivos, el objetivo y
  la evidencia que necesita: superficie de escritura explicita, cifras con su
  fuente y el comando que mide.
- **CodeGraph y los inventarios primero**: `analisis/pre19/`, `COBERTURA-PIEZAS.md`
  y el indice del proyecto localizan el codigo sin releer el repositorio entero.

### 3. Optimizacion de pruebas
- Primero la **prueba especifica del cambio** (`--filter`), despues la suite.
- Las validaciones completas compatibles se **agrupan** en una sola corrida.
- Se **reutiliza evidencia anterior** mientras siga siendo valida: una corrida
  con su SHA sirve mientras el arbol no se mueva.
- Se **repite solo lo invalidado** por el cambio, salvo aceptacion integral
  obligatoria, que exige la puerta completa.
- **Exclusividad de recursos** en mediciones de rendimiento: una ventana Godot
  por sesion y ninguna campana ni ventana compartiendo maquina con una medicion.

### 4. Coordinacion e integracion
- Se integra **inmediatamente** la unidad terminada que cumpla sus requisitos.
- Una tarea terminada **no espera** a que cierre el ciclo.
- Cada validacion se cita con **referencia Git exacta** (SHA corto y comando).
- **No se modifica el candidato mientras corre su aceptacion definitiva.**
- Se conservan las **siete reglas de vigilancia de sesiones**.

### 5. Medicion de productividad
Cada informe registra, ademas de la tabla de siempre:

| indicador | como se obtiene |
| --- | --- |
| subagentes activos | sesiones con estado nominal |
| tareas terminadas e integradas | `TODO.md` marcado en el mismo commit |
| tiempo por unidad | primer mtime del worktree hasta el commit de integracion |
| tokens consumidos | solo cuando el runtime los expone; si no, `no disponible` |
| espera para integracion | tiempo entre el resultado del subagente y su commit |
| tareas desbloqueadas | filas de la matriz que pasan a tener candidato |
| pruebas repetidas y su justificacion | que cambio y por que invalido la evidencia anterior |
| oportunidades de optimizacion | agrupaciones y divisiones detectadas |

Estos indicadores no son un adorno: **la espera de integracion y las pruebas
repetidas son los dos costos que se corrigen primero**, porque son tiempo
perdido sin producir evidencia nueva.
## Cierre de la fase V3.2 — estado al 02/12/2026 01:27

**Medido en `1d55cd3`, con `pwsh tools/verify.ps1` en verde completa.**

| cifra | valor | comando |
| --- | --- | --- |
| casos | **1220** | `dotnet test` |
| suites | **176** | `dotnet test --list-tests` |
| suites auditadas | **176 / 176**, 0 sin auditar | `cobertura-mutacion.ps1` |
| pruebas auditadas | **509 de 1220 (41,7 %)** | idem |
| huecos abiertos | **0** | idem |
| escenas | **28 en verde** | `verify.ps1` |

**Ciclos**: PRE19 **aceptado con reservas** (tres revisiones independientes).
C19 **terminado en todo lo que no depende de una firma**: 18 tarjetas, 17 con
prueba, `C-08b` bloqueada por `D-6`, `C-13` con su mitad relativa escrita.
C20, C21, C22, C23 y C24 tienen **preparacion integrada y no calificante**
(`analisis/c20`, `c21`, `c22`, `c23`, `c24`).

**Lo que falta es decision del propietario**, y esta en
`analisis/DECISIONES-PENDIENTES.md` (65 decisiones, cinco bloques, con opciones,
consecuencia y recomendacion; ninguna tomada por un agente).

**Cero items abiertos** al cerrar la sesion. Los cuatro que quedaban se
resolvieron sin decidir nada: `641` (la lista de caracteristicas decia un
renderer y corria otro: se alineo la declaracion, no el motor), `650` (`nave_px`
leia un cuadro congelado del menu: 94 -> 32 con captura viva), `688` (el orden
del HUD es deliberado: se declaro la divergencia) y `676` (dos tablas de indice
que el script no sabia leer: `41 -> 32` huecos cerrados sin perder una prueba).

**Deudas declaradas y no cerradas**: `R34`/`R35`/`R44` sin opciones escritas,
`173` aplazado por decision del propietario, y **11 de las 18 campanas de C19
solo tienen diente de oraculo o de arnes** (declarado en `C19-CAMPANAS.md`
§1.0-1: demuestran que su asercion esta viva, no que el codigo de produccion sea
el que la hace pasar).

**Reglas que esta fase agrego al registro** y que hay que conservar: vigilancia
por sesiones, dependencias por tarea, metodologia de maxima productividad y la
distincion entre **trabajo pendiente** y **firma pendiente**.
## Contraste de las 29 tareas (02/12/2026)

**Regla permanente: cobertura de riesgos NO es cumplimiento de objetivos.**

El paquete V3.2 declara **29 tareas** en `plan/TAREAS.json` (7 de PRE19, 22 de
C19-C24). Cada una tiene un objetivo propio. Las campañas de C19 cubren el
catalogo de riesgos de `pre19-matriz.csv` (44 filas R + 615 + 173 + 12 N), **y
ese catalogo no es la lista de tareas**: una tarea puede quedar sin cumplir
mientras todos los riesgos asociados esten cubiertos.

**Por eso, en cada supervision:**

1. **Contrastar las 29 tareas** con `analisis/AUDITORIA-29-TAREAS.md`, **no solo
   los ciclos**: once completas, cuatro parciales, nueve no iniciadas y cinco
   bloqueadas por decision, al 02/12/2026.
2. **Leer el objetivo de la tarea**, no su nombre: `C19-C` pide **comparar
   aceleracion temporal y subsistemas**, y ninguna de las 18 campanas lo hace
   entero (**`C-14` cubre estado, tiempo e invariante a warp maximo, no los
   escalones, la continuidad de modo ni los subsistemas**).
3. **Una tarea no ejecutada es `NO INICIADA`**, no `PARCIAL`; una ejecutada a
   medias es `PARCIAL` con lo que falta escrito.
4. **Reasignar en la misma pasada** cualquier plaza que se libere, sin esperar al
   siguiente disparo.

**Caso que la origino**: tres dictamenes de `C19-R` revisaron las campanas y
ninguno miro la tarea `C19-C`. La auditoria de las 29 la encontro parcial: los
riesgos estaban cubiertos, el objetivo no.

## 16. Todo texto visible es traducible (PERMANENTE, 02/12/2026)

**Criterio**: **todo texto VISIBLE PARA EL JUGADOR es traducible**; **identificadores internos, datos persistentes y logica del nucleo intactos**; **presentacion separada del dato cuando haga falta**. Incluye cadenas que viven en el nucleo y el jugador lee en pantalla (UpgradeTree.cs:86, motivo de UpgradeRules.CanBuy). **Si traducir exigiera cambiar el formato de un archivo del jugador, es decision del propietario.**

**Orden de trabajo**: terminadas las unidades en vuelo, **priorizan las mediciones que exigen exclusividad del equipo** (729, 730, 731), **sin lanzar procesos que impidan medirlas**.

## 17. Politica dinamica de modelos (PERMANENTE, 02/12/2026)

**Catalogo real consultado** (	ools.opencode.models): cinco proveedores configurados. Estado de autenticacion MEDIDO en esta sesion, no supuesto:

| proveedor | estado medido | evidencia |
|---|---|---|
| OpenCode Go | **cuota semanal agotada** | error del worker del 727, 08:57 |
| nvidia | **REAUTORIZADO (02/12/2026, decision del propietario)** | `minimaxai/minimax-m3.1-flash` medido `status: active`, variantes `none`/`thinking`, coste 0; las sesiones colgadas (727, 731) eran de otro modelo |
| github-copilot | **CUOTA MENSUAL EXCEDIDA (02/12)** | `gpt-6.1-terra` y `claude-sonnet-5.5` rechazados con cero trabajo escrito |
| alibaba-token-plan-cn | **clave invalida, NO USABLE** | error de autenticacion del 730 |
| openai | **cuota agotada observada para `gpt-6.1-sol` (02/12)** | fallo dos lanzamientos seguidos con "usage limit reached"; antes completo 735/736/727; no acredita disponibilidad actual de otros modelos |
| opencode / `deepseek-v4.1-flash-free` | **cuota gratuita agotada observada** | antes una sonda ejecuto comandos y devolvio salida literal; la sesion del 742 termino por cuota |
| ollama-cloud | catalogado, sin probar | - |

**Preferencia:** `nvidia/minimaxai/minimax-m3.1-flash` (NVIDIA MiniMax M3.1 Flash), verificado `active` el 02/12/2026; si no esta disponible, `openai/gpt-6.1-terra` con esfuerzo `medium`. NVIDIA deja de estar excluido. La preferencia no presupone disponibilidad: se mide antes de lanzar y no se reintenta en bucle ante saturacion.

**Regla de seleccion dinamica** (en este orden):
1. **Disponibilidad medida primero**: la tabla de arriba se actualiza con cada fallo y cada exito; un proveedor caido por cuota no se reintenta hasta nueva orden del propietario, uno caido por saturacion se reintenta UNA vez en la misma sesion y luego se migra.
2. **Complejidad de la tarea**: revision adversarial, arquitectura y persistencia -> modelo frontera; medicion mecanica, exportacion e informes -> modelo medio; lectura y clasificacion -> variante rapida.
3. **Velocidad**: las variantes -fast/-ultrafast se reservan para trabajo mecanico acotado; nunca para revision adversarial.
4. **Coste**: considerar el coste sin desplazar la preferencia indicada ni comprometer la aptitud.
5. **Fiabilidad demostrada**: un proveedor que completo una unidad esta sesion pesa mas que uno solo catalogado.

**Ante agotamiento o saturacion**: alternativa autorizada de la tabla, **worktree y trabajo parcial se conservan**, **nunca se duplica una sesion viva** (regla 3 primero), y el cambio de modelo se anota en TODO.md.

**Auditorias independientes**: la independencia se exige por contexto de revisión, incluso si se utiliza el mismo proveedor que para la implementación. La preferencia indicada no sustituye esa independencia ni demuestra disponibilidad.

## 18. Asignación por capacidad real (02/12/2026)

- `gentle-ai-worker`: implementación y modificación de código.
- `gentle-ai-verify`: compilación, ejecución de pruebas y validación.
- `gentle-ai-explore`: investigación y análisis.
- El coordinador recupera archivos, coordina reservas e integra resultados.

Antes de asignar, comprobar las capacidades y restricciones reales del agente.
Si una parte excede sus permisos, separar el trabajo y asignarla al agente
adecuado. No repetir intentos incompatibles ni suponer que un permiso existe.

## 19. Copias aisladas y rutas en Windows (PERMANENTE, 02/12/2026)

Una copia aislada se hace con PowerShell y rutas absolutas verificadas. La
salida de la consola nunca se interpreta como una ruta.

| Regla | Cómo se cumple |
|---|---|
| PowerShell para archivos en Windows | `New-Item`, `Copy-Item` y `Move-Item` con `-LiteralPath` y rutas absolutas. Prohibidos `bash -lc` y `mktemp` de Git para crear rutas. |
| Validar antes de copiar | Mostrar `Get-Location` y la ruta destino resuelta antes de la primera copia. |
| Destino temporal fuera del repositorio | El destino va bajo `%LOCALAPPDATA%\Temp\opencode\...`. Si la ruta resuelta empieza por la raíz del repo, la copia no arranca. |
| La consola no es una ruta | El texto de un warning no se concatena a un destino. Si un comando devuelve texto inesperado, se aborta. |
| Destino inválido, copia interrumpida | Si el destino no existe, no está vacío o no está en el volumen esperado, la copia se detiene y se reporta. |

Comprobación mínima antes de cada copia, en este orden:

1. `(Get-Location).Path` coincide con la raíz esperada.
2. El destino existe, está vacío y no está dentro del repositorio.
3. Origen y destino están en el mismo volumen cuando la operación sea un
   traslado.

Procedimiento oficial: `pwsh tools/copia-aislada.ps1 -Nombre <nombre>
-Origen <ruta>`. El script resuelve el destino bajo
`%LOCALAPPDATA%\Temp\opencode`, lo valida antes de copiar y deja la ruta
resuelta en `RUTA.txt` dentro del scratch. Los agentes no improvisan
`mktemp` ni `robocopy` por su cuenta, y leen la ruta de `RUTA.txt`, nunca de la
salida de la consola.

Incidente que lo hizo nacer (02/12/2026, 13:40). `mktemp` de Git Bash devolvió
su ruta junto con un warning de inicialización; ese texto se concatenó al
destino de `robocopy`, que interpretó el warning como ruta y empezó a copiar
dentro de `<repo>`, dejando un directorio de 98.872 entradas cuyo nombre
contenía el propio warning. Se recuperó trasladando ese árbol a una cuarentena
fuera del repositorio, sin borrar contenido:
`%LOCALAPPDATA%\Temp\opencode\quarantine\<repo>-copia-accidental-2026-12-02`.
