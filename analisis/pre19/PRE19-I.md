# PRE19-I — Consolidación de los cinco inventarios (ítem 624, refrescado en el 635 y en el 643)

Unidad de consolidación, paquete V3.2. Árbol de la consolidación:
`<repo>-worktrees\ors-pre19-i`, 01/12/2026, **`sha_origen` `81a5e9c`**.
Superficie escrita: este archivo y `analisis/pre19/pre19-matriz.csv`. No se
modificó código, pruebas, documentos existentes, los cinco inventarios ni el
paquete: `plan/TAREAS.json` se leyó y **no se tocó**. No se ejecutó Godot ni
ninguna escena.

Refresco del ítem 635: árbol `<repo>-worktrees\ors-pre19-fix`, rama
`feat/pre19-fix`, **`sha_destino` `c2d2de0`**, árbol limpio (`git status
--short` sin líneas). `ACEPTACION.md:15` pide «SHA inventariado y SHA de C18;
justificar reutilización si el candidato cambió»: entre `81a5e9c` y `c2d2de0`
hay **53 commits** (`git rev-list --count 81a5e9c..c2d2de0` → `53`), y §3.3 declara
qué cerró cada uno y qué citas se movieron.

Refresco del ítem 643: árbol `<repo>-worktrees\ors-pre19-fix2`, rama
`feat/pre19-fix2`, **candidato `5456f04`**, que es el árbol que revisó
`PRE19-R2` (`PRE19-R2.md:54`). Los campos que `ACEPTACION.md:15` pide para
`pre19` se declaran acá, cada uno con su medición:

| campo | valor | cómo se midió |
|---|---|---|
| `sha_inventariado` | `81a5e9c` | árbol de los cinco inventarios (§1) |
| `sha_destino` | `5456f0457bdfd421eb27f5d5a6265e1c719d5d3d` | `git rev-parse 5456f04`; reutilización justificada abajo |
| `sha_c18` | `85d5ae0f327eca9ba8cbc13a23ed029a7be50002` | `C18QUATER-VALIDACION.md:8`; discrepancia con el cierre resuelta en §10.3 |
| `revisor` | `PRE19-R2` (ítem 642) | `PRE19-R2.md:1-10` |

**Reutilización de las mediciones de `c2d2de0` en el candidato `5456f04`**
(`ACEPTACION.md:15`; `REGLAS.md:13` exige SHA original, SHA destino y huellas
comparadas). Medido en este árbol, no afirmado:

- `git rev-list --count c2d2de0..5456f04` → **6** commits, y los seis son de
  documentación: `5456f04` cierra el 635 y abre el 640 y el 641, `58ef912`
  integra esa rama, `496a51b` trae el inventario refrescado y las dos áreas,
  `f176b27` las reglas de paralelismo por tarea, `22294a8` las cuatro
  preparaciones adelantadas y `1ccb12f` las reglas de supervisión.
- `git diff --stat c2d2de0..5456f04` → cuatro archivos: `TODO.md` (+6),
  `analisis/COLA-UNIDADES.md` (+61), `analisis/pre19/PRE19-I.md` y
  `analisis/pre19/pre19-matriz.csv`; 351 inserciones y 72 borrados.
- `git diff --stat c2d2de0..5456f04 -- src game tests tools` → **sin líneas**.
  Ninguna cifra de §3.3 ni de §10 cambia, y `PRE19-R2.md:52-62` re-midió las
  principales en el candidato: coinciden.

`sin_impacto: true`, entonces, es una medición. La declaración se escribió sobre un
árbol posterior al candidato, y **ese árbol tiene SHA y va escrito**: `e92b5e3`, que
es donde el 8 y el «sin líneas» se reproducen
(`git rev-list --count 5456f04..e92b5e3` → **8**; `git diff --stat
5456f04..e92b5e3 -- src game tests tools` sin líneas). La cita decía `HEAD` y por
eso envejeció: **la distancia al árbol vivo crece con cada unidad que se integra**,
así que la misma frase, leída hoy, describe otro árbol. Medida entre SHAs
nombrados —la única forma que no envejece— da `5456f04..45b4335` → **38** commits y
**503 inserciones con 13 borrados** de producto (`PlayerFile.cs` 78/4, las dos
suites de `PlayerFile` 52/0 y 38/0, y `tools/verify.ps1` 335/9) y
`5456f04..ffa2c57` → **47** commits y **506 inserciones con 16 borrados**
(`verify.ps1` 338/12). **Regla que queda escrita: una distancia entre SHAs
declarada una vez envejece en la unidad siguiente; la corrección no es re-medirla
cada vez, es dejar de afirmar sobre `HEAD`.** Nada de esto mueve el
`sin_impacto` del candidato —el par medido es `c2d2de0..5456f04`, y sigue sin
líneas de producto—, pero cada cifra queda atada al árbol que describe. `C24.md:12`
sigue obligando a religar el manifiesto al commit final de la entrega: el candidato
de esta declaración es el que revisó PRE19-R2, no el commit que la contiene.

Fuentes leídas, todas de este árbol: `analisis/CONTRATO-HANDOFF.md`,
`analisis/pre19/PRE19-F.md` (616), `PRE19-M.md` (617), `PRE19-P.md` (618),
`PRE19-J.md` (619), `PRE19-E.md` (620), `analisis/c00a/matriz-riesgos.csv`,
`TODO.md:718-751`, `tools/verify.ps1`, y del paquete
`%TEMP%\opencode\ORS-V3-2\ORBITAL_C19_C24_V3_2\`: `preparacion/INVENTARIO.md`,
`control/ACEPTACION.md`, `control/REGLAS.md`, `plan/TAREAS.json`,
`plan/PARALELISMO.md`, `ciclos/C19.md`…`C24.md`,
`analisis/CIERRE_C18_Y_TRASPASO.md`, `analisis/DECISIONES_DEL_INFORME.md`.

Dos límites del encargo, declarados por adelantado porque condicionan las
conclusiones: **no se usó `git` para juzgar la vigencia** (una única consulta de
solo lectura, `git status --short`, devolvió árbol limpio y no se usó para
ninguna conclusión de SHA), así que la igualdad de SHA entre los cinco worktrees
**no está verificada aquí** y PRE19-R debe comprobarla (`ACEPTACION.md:15` la
exige para PRE19); y **no se ejecutó la suite**, así que las cifras de casos y
suites se citan con la fuente que las midió, no se re-midieron.

Los dos límites están cerrados en el refresco: §10 mide el área `Git` con los
comandos de `INVENTARIO.md:17`, y §3.3 re-mide casos y suites en `c2d2de0`.

---

## 1. Qué se consolidó y con qué regla

La base es `analisis/c00a/matriz-riesgos.csv` (44 filas `R01`–`R44`, más `615` y
`173`, que viven en `TODO.md`). Sobre esa base se aplicaron, sin crear una
segunda cola (`INVENTARIO.md:25`), tres operaciones:

1. **Actualizar** la fila con lo que un inventario midió, dejando escrito qué
   cambió y con qué línea.
2. **Cerrar** la fila sólo cuando una unidad ya integrada lo demuestra
   (`TODO.md:732-735`, `PRE19-P.md:303-315`).
3. **Agregar** una fila nueva con identificador propio (`N-01`…`N-12`) cuando un
   hallazgo no tenía fila. Una fila nueva no renumera ni duplica una `R`.

Regla de deduplicación aplicada: dos hallazgos que describen el mismo código son
una sola fila con dos caras. `R07` (masa e inercia) y `R41` (las dos copias de la
fórmula) siguen separadas porque la matriz las usa como riesgo y como
duplicación, pero la campaña que las cierra es la misma (`C-12`); `R32` sigue
separada de `R34`/`R35`, porque las desbloquea sin compartir unidad con ellas.

`PRE19-R §5` encontró tres pares más que esta regla no declaraba, y
`PRE19-R2 §5` el cuarto; `PRE19-R3 §3(e)` midió que el par que la propia regla ya
declaraba —`R07`/`R41`— estaba excluido de la resta con una razón falsa. Quedan
declarados aquí, como cinco pares (ítems 635, 643 y 657):

| par | por qué es el mismo código | evidencia |
|---|---|---|
| `R37` ↔ `N-02` | `R37` pide persistir cada corrida y `N-02` es esa misma falta: dos filas, dos tareas, un defecto. **Las dos están cerradas por 622** | `pre19-matriz.csv:38` contra `:49`; `verify.ps1:506-520` |
| `R17` ↔ `N-06` | la restitución `e = 0` sin fila de especificación es `D-09`, y `N-06` la enumera junto a `D-04` y `D-10`: **se solapan sólo en `D-09`** | `:18` contra `:53`; `PRE19-F.md:181-187` |
| `R43` ↔ `N-09` | «`Load` no atrapa `UnauthorizedAccessException`» es literal en las dos; una sola unidad, `T-N10` | `:44` contra `:56`; `GameSettingsStore.cs:64` |
| `R18` ↔ `R25` | `R18` nombra el bypass de `EvaRules.cs:483` y `R25` declara como faltante esa misma gravedad sin lector único: **una sola unidad de reparación**, la de `D-4`, igual que el par `R17`/`N-06` | `:19` contra `:26`; `PRE19-E.md:76`; §5 `D-4` |
| `R07` ↔ `R41` | `R07` mide la masa y la inercia y `R41` es la misma deuda vista como duplicación: **una sola campaña, `C-12`, y una sola tarea** | `analisis/c19/C19-CAMPANAS.md:711` («Es R07 (P0) y R41»), `:1324` y `:1335`; `pre19-matriz.csv:8` y `:42` |

Resultado: **58 filas** en `analisis/pre19/pre19-matriz.csv`, con 58
identificadores distintos, que son **53 hallazgos distintos** si se descuentan
los cinco pares de arriba: dos filas se cierran con una tarea (`R37`/`N-02`,
`R43`/`N-09`), `R17`/`N-06` comparten sólo `D-09`, `R18`/`R25` comparten la
unidad de `D-4` y `R07`/`R41` comparten `C-12`. La cuenta publicada hasta el 642
decía **55** porque no estaba descontado el cuarto par, aunque su fila ya
compartía unidad: la regla se aplicó a un par y se olvidó en otro de la misma
clase (`PRE19-R2.md:142-151`). Hasta el 656 decía **54** porque `R07`/`R41` se
excluía de la resta con la razón «no comparten tarea», que es falsa: `C-12`
declara cubrir las dos filas y lo dice con esas palabras (`C19-CAMPANAS.md:711`),
así que el par cumple exactamente la regla y descuenta como los otros cuatro. El
único grupo que no descuenta es el de `R32` con `R34`/`R35`: `R32` es la condición
que las desbloquea —y de la que `R33` declara su deuda— sin compartir unidad con
ninguna de las tres. Reparto consolidado: **16 quedan cerradas o cubiertas** con la
evidencia citada —las doce que ya estaban (`R06`, `R09`, `R10`, `R11`, `R19`,
`R23`, `R26`, `R27`, `R28`, `R29`, `R30`, `R33`) más `R37`, `615`, `N-02` y
`N-04`, cerradas en `c2d2de0` (§3.3)—; **12 son nuevas**; **3 son bloqueos**
(`R34`, `R35`, `R44`); **4 filas de decisión de producto siguen abiertas** (`R18`
y `R25`, que son una sola decisión, `D-4`; `R20`; `R32`) más `173`, aplazada; el
resto son coberturas parciales o filas documentales.

---

## 2. Mapa de no duplicación

El paquete prohíbe repetir campañas que ya existen (`C19.md:15` «Reutilizar C14,
no repetir mismas propiedades»; `DECISIONES_DEL_INFORME.md:18-26`). Esta es la
frontera que la consolidación fija, con la columna que dice **qué agrega** cada
ciclo:

| Inventario | Lo que ya está medido | Lo que C19-C24 **no** debe repetir | Lo que sí falta |
|---|---|---|---|
| PRE19-F (616) | 19 modelos con fórmula, unidades y límite (`PRE19-F.md:20-40`); 12 oráculos independientes (`:53-66`); 14 campañas candidatas con tolerancia derivada (`:212-227`) | el mapa modelo↔oráculo y las propiedades de C14 | ejecutar las campañas, con tolerancia aprobada antes de ver el resultado |
| PRE19-M (617) | hardware real (`:18-32`); qué mide `--perf-test` y qué decide sin `--perfil` (`:47-88`); baseline: build 10,43 s, suite 1174 en 3,87–6,24 s, perfil 1,61 s (`:166-220`) | la descripción del instrumento y su separación digest/tiempo | fotograma real, GPU, profiler, repeticiones en reposo (los seis puntos de `:229-241`) |
| PRE19-P (618) | los 11 lectores con rango y dueño (`:22-34`); 12 sitios de escritura (`:80-93`); qué garantiza y qué no `PlayerFile` (`:100-133`); 13 fallos con su camino (`:298-315`) | la tabla de lectores y la matriz de fallo | canario de aislamiento, recuperación automática, concurrencia |
| PRE19-J (619) | camino mínimo de jugador (`:16-31`); 3 desafíos y 2 tutoriales con condición exacta (`:66-111`); 28 banderas (`:168-197`); R09 verificado 12/12 (`:247-265`); 8 decisiones de `game/` sin prueba, de 9 filas (`:286-296`) | el censo de misiones y de pantallas | matriz E2E con checkpoints, lista XAG, ventana real del candidato final |
| PRE19-E (620) | deuda por ID (`:69-83`); cifras y su fuente única (`:104-147`); qué automatiza cada script (`:187-207`); el fallo intermitente sin registro (`:213-249`) | la tabla de deuda y el mapa de automatización | persistir corridas, resolver o aceptar la deuda heredada |

Ningún ciclo repite el inventario de otro: C19 ejecuta contra oráculos externos,
C20 mide fotograma, C21 provoca fallos, C22 recorre misiones, C23 mide interfaz,
C24 exporta y re-ejecuta sobre el SHA final (`REGLAS.md:13`).

---

## 3. Matriz consolidada

El archivo vivo es `analisis/pre19/pre19-matriz.csv`. Columnas: `id`, `clase`,
`prioridad`, `estado_consolidado`, `ciclo`, `delta_pre19`, `evidencia_esperada`,
`fuente`. La prioridad se conserva la que ya tenía cada fila; en las doce filas
nuevas dice `s/clasificar` a propósito, porque clasificar es de PRE19-R y del
propietario (`REGLAS.md:4`).

### 3.1 Filas cuyo estado cambió

| fila | estado en el CSV base | estado consolidado | con qué evidencia |
|---|---|---|---|
| `R06` | abierto | cerrado por 604 y 607; C21 vuelve a pedirlo sobre copias | `TODO.md:732,735`; `C21.md:19` |
| `R10` | abierto | cerrado (fuzz de `PartStructure`) | `TODO.md:732` |
| `R11` | abierto | cerrado (matriz estado×acción) | `TODO.md:733` |
| `R19` | abierto | cerrado (fuzz de `SaveGame`) | `PRE19-P.md:303` |
| `R23` | abierto | cerrado (conservación de fondos) | `TODO.md:733` |
| `R27`, `R28` | abierto | cerrados (fuzz de ajustes y de teclas) | `PRE19-P.md:306,308` |
| `R29` | abierto | cerrado (claves de `game/` por técnica de fuente) | `TODO.md:734`; `PRE19-J.md:315` |
| `R37` | abierto | **cerrado por 606 y 622**: los tres códigos de salida y el registro por corrida; es el mismo defecto que `N-02` | `TODO.md:734,750`; `verify.ps1:506-520`, `:734` |
| `R09` | decisión abierta | **cerrada por medición**: el catálogo coincide 12 de 12; el documento quedó corregido por 625 y 627, así que sólo resta la guarda `T-N12` y la elección menor de `D-3` | ver §5.3; `TODO.md:752,754` |
| `R17` | abierto | el oráculo está y muerde; la **regla** sigue sin fila de especificación | `PRE19-F.md:181-187` |
| `R18` | P2; EVA y rodadura esquivan el lector | el único bypass es `EvaRules.cs:483`; la rodadura usa `ContactGravityMagnitudeAt` (`:1057`) y el HUD ya usa la puerta (`:349`) | verificado en este árbol |
| `R32` | «26 179 líneas» | **27 432** no vacías en 37 archivos, **13 177** de producción en `c2d2de0` (en `81a5e9c`: 27 064 / 13 105) | medido aquí; `PRE19-J.md:329-335` |
| `R36` | «49 filas, 41 huecos» | 797 filas, 0 huecos abiertos, 13 no resueltas, 36 sin prueba concreta | `PRE19-E.md:108-109` |
| `R20` | «nueve archivos» | **once** lectores, 7 igualdad / 2 rango / 1 heredado / 1 sin control | `PRE19-P.md:36` |
| `R41` | cita `FlightSimulator.cs:1217-1230` | la copia está en `:1236-1249` | `PRE19-F.md:31` |

### 3.2 Filas agregadas (doce)

| fila | hecho | tarea |
|---|---|---|
| `N-01` | 1.85/2.2/1.47 (`ThermalModel.cs:40,46,52`), `−500` (`:59`) y no tiene `HeatingTau` | 621 |
| `N-02` | `verify.ps1` decide por código de salida e imprime la suite con `Tee-Object -Variable`, sin guardar stdout, stderr ni SHA por corrida | 622 · **cerrada en `c2d2de0`** |
| `N-03` | la prueba de pantallas escribe `ajustes.json`, `teclas.json` y `sistema.json` reales con `File.WriteAllText` y los restituye fuera de `PlayerFile` | 623 |
| `N-04` | `.bak` de una sola generación y **cero** lectores que lo abran | T-N05 · **cerrada por 626 y 629** |
| `N-05` | no existe `export_presets.cfg` en el árbol (0 coincidencias) y C24 exige preset real | T-N06 |
| `N-06` | tres reglas físicas sin fila de especificación: descuento de ascenso 2.5 (D-04), restitución `e = 0` (D-09), contacto sin rebote (D-10) | T-N07 |
| `N-07` | `GravityAtRadius` divide por `r²` sin la guarda de `1e-12` que sí tiene `GravityAt` | T-N08 |
| `N-08` | `partida.json` tiene cuatro lectores y dos no miran la versión: el mundo y los tutoriales se aplican antes del rechazo | T-N11 |
| `N-09` | `GameSettingsStore.Load` sólo atrapa `IOException` | T-N10 |
| `N-10` | `piezas.json` tiene lector y escritor y ningún llamador de producción | T-N16 |
| `N-11` | `INTERMITENTE-C18` sin registro: el manifiesto exige RESUELTA o ACEPTADA_EXPRESAMENTE | T-N14 |
| `N-12` | el supervisor sólo vive en prosa y `automation.list` devuelve vacío | T-N15 |

### 3.3 Refresco al SHA `c2d2de0` (ítem 635)

La consolidación es verdadera en `81a5e9c` y estaba vencida en el candidato. Esto
es lo que cerró la diferencia, medido en este árbol:

| fila | estado publicado | estado medido en `c2d2de0` | evidencia |
|---|---|---|---|
| `N-02` | abierto, 622 pendiente | **cerrado**: cada corrida abre carpeta en `analisis/ejecuciones/`, se firma con `git rev-parse HEAD` y guarda los dos archivos de salida por paso | `verify.ps1:402-410`, `:506-520`, `:734`, `:1307-1324`; `TODO.md:750` |
| `R37` | abierto (parcial) | **cerrado**: es el mismo defecto que `N-02` y la misma tarea | `TODO.md:734,750` |
| `N-04` | abierto, `T-N05` | **cerrado**: el respaldo tiene lector con cuarentena; el primero que lo abre es `PlayerFile` | `PlayerFile.cs:43-49`, `:106-118`; `PlayerFileBackupTests.cs` (289 líneas), `PlayerFileQuarantineTests.cs` (238); `TODO.md:753,756` |
| `615` | abierto | **cerrado**: la familia mide sólo con ventana y en `--headless` declara `NO_MEDIDO`, sin publicar un verde | `SelfTest.Hud.cs:3448-3499`; `TODO.md:743` |
| `R09` (documental) | el documento publica doce divergencias que no existen | **cerrado** por 625 y 627: el documento se corrigió y el premio quedó en 198 | `TODO.md:752,754` |
| `R34` | «bloqueada por R32; … y 615 afecta la medición de píxeles» | la primera mitad sigue; **la premisa de 615 ya no es cierta**: no hay medición de píxeles en headless porque no la pretende | `SelfTest.Hud.cs:3465` |

Las citas de `verify.ps1` se corrieron con el cambio de 622. Ninguna de las
viejas resuelve hoy al contenido que afirmaba:

| cita publicada | qué era en `81a5e9c` | línea en `c2d2de0` |
|---|---|---|
| `verify.ps1:121` | tope por escena | **`:141`** — `$limiteSegundos = 120` |
| `verify.ps1:197-243` | lista de escenas | **`:233-281`** — `$autotests` `:233`, `$perfiles` `:264`, `$escenasExplicitas` `:272`, `$banderasEscena` `:281` |
| `verify.ps1:199` | `--menu-test` dentro de la puerta | **`:235`** |
| `verify.ps1:250-252` | `-ListarEscenas` | **`:286`** |
| `verify.ps1:824-825` | el `Tee-Object -Variable` de `N-02` | **ya no existe**: esa zona es hoy el registro por corrida (`:506-520`) |

Cifras re-medidas aquí, todas con su comando:

| magnitud | `81a5e9c` | `c2d2de0` | comando |
|---|---|---|---|
| `game/Scripts`: archivos / líneas totales / no vacías | 37 / 31 196 / 27 064 | **37 / 31 618 / 27 432** | `Get-ChildItem game\Scripts -Recurse -Filter *.cs` + conteo de no vacías |
| `game/Scripts` no vacías de producción (sin `SelfTest.*`) | 13 105 | **13 177** | ídem, separando `SelfTest.*` (15 archivos, 14 255) de los 22 de producción |
| casos de la suite | 1174 | **1187**, 0 omitidas | `dotnet test tests\Ors.Core.Tests\Ors.Core.Tests.csproj` → `Superado: 1187, Omitido: 0` |
| suites | 155 | **157**, con auditoría **155**, sin auditoría **2** | `pwsh tools\cobertura-mutacion.ps1` → `suites con auditoria: 155 / 157` |
| pruebas auditadas | 470 / 1174 (40,0 %) | **470 / 1187 (39,6 %)** | ídem |
| filas de veredicto y huecos | 797 filas, 0 abiertos | **797** (756/8/23/10), **0 abiertos** | ídem |

**Hallazgo del refresco:** las dos suites sin auditoría son `PlayerFileBackupTests`
y `PlayerFileQuarantineTests` — `0` coincidencias en `analisis/PRUEBAS-DIENTES*.md`.
`ACEPTACION.md:22` exige `suites_pendientes = 0` al cierre, así que hoy hay dos
pendientes; la fila de mutación de ambas cae en `T-C16-03`, que ya es la tarea de
`R36`.

---

## 4. Catálogo adaptado de las 29 tareas

Se parte de `plan/TAREAS.json` (29 tareas: 7 de PRE19 y 22 de C19-C24). Estados
con la nomenclatura de `ACEPTACION.md:1`. «Entregada» no es PASS: el PASS de
PRE19 exige revisión independiente (`ACEPTACION.md:15`), y esa revisión es
PRE19-R.

### 4.1 Ya hechas

| tarea | estado | evidencia |
|---|---|---|
| `PRE19-F` | entregada (616) | `TODO.md:744`; `PRE19-F.md` |
| `PRE19-M` | entregada (617) | `TODO.md:745`; `PRE19-M.md` |
| `PRE19-P` | entregada (618) | `TODO.md:746`; `PRE19-P.md` |
| `PRE19-J` | entregada (619) | `TODO.md:747`; `PRE19-J.md` |
| `PRE19-E` | entregada (620) | `TODO.md:748`; `PRE19-E.md` |
| `PRE19-I` | **entregada aquí** (624) | este archivo y `pre19-matriz.csv` |
| `632` | **absorbida por el 635** en contenido: refresco al SHA, tres pares declarados y SHA en el encabezado; su casilla en `TODO.md:759` sigue en `[ ]` | §3.3; `TODO.md:759` |
| `633` | **absorbida por el 635** en contenido: las áreas `Git` y `Motor`; su casilla en `TODO.md:760` sigue en `[ ]` | §10; `TODO.md:760` |

Las dos casillas siguen abiertas en `TODO.md:759-760` aunque su contenido está
cerrado acá: este informe no escribe `TODO.md` (superficie del ítem 643), así que
las cierra la unidad que integra la cola, en la misma pasada que este archivo.

### 4.2 No aplican como trabajo nuevo (reutilización con delta)

| tarea | por qué no aplica | delta que queda | condición |
|---|---|---|---|
| `C19-A` «Mapear modelos y oráculos» | `PRE19-F.md:20-110` ya es esa matriz, con unidades, límites y tolerancia derivada | ninguno | registrar la reutilización con `sha_origen` `81a5e9c` y `sha_destino` `5456f04` (`ACEPTACION.md:12`): el encabezado de este archivo y §3.3 lo declaran, y la distancia con `c2d2de0` está medida en el encabezado |
| `C21-A` «Inventariar persistencia y aislamiento» | `PRE19-P.md:22-315` ya trae la tabla de lectores y la matriz de fallo de 13 filas | el **canario de ruta**: demostrar que `user://` está aislado antes de provocar fallos (`C21.md:6`) | probar el aislamiento hoy no es posible: la prueba de pantallas escribe archivos reales (`N-03`) |

### 4.3 Pendientes, con su precondición

| tarea | estado | precondición nueva que agregó la consolidación |
|---|---|---|
| `PRE19-R` | pendiente | debe ser autor distinto de los cinco inventarios y de esta consolidación (`PARALELISMO.md:9`); debe verificar el SHA |
| `C19-B` | pendiente | `N-01` corregido (hoy el documento de contraste publica otro modelo) y decisiones D-6/D-7 |
| `C19-C` | pendiente | ninguna campaña de `PRE19-F.md:212-227` mide tiempo de warp; hay que agregar la comparación de `C-14` |
| `C19-R` | pendiente | — |
| `C20-A` | pendiente parcial | `PRE19-M` diseñó el instrumento, no los escenarios que pide `C20.md:8` (menú, editor con tamaño límite, mapa, vuelo, warp) |
| `C20-B` | **bloqueado** | D-8 (hardware y FPS objetivo) y falta el instrumento de fotograma: `PRE19-M.md:113-117` no encuentra captura de FPS |
| `C20-R` | pendiente | — |
| `C21-B` | **bloqueado** | `N-03` resuelto (`C21.md:6`: si no se puede aislar, se bloquea la campaña) y D-1 (contrato de versiones) |
| `C21-C` | **bloqueado** | decisión `presupuesto_resistencia`: no hay duración aprobada en ningún documento |
| `C21-R` | pendiente | — |
| `C22-A` | pendiente | `PRE19-J` dio el censo, no la matriz E2E con checkpoints, seed y timeout que pide `C22.md:10` |
| `C22-B` | **bloqueado** | D-10 (qué misiones son obligatorias); la ventana real sigue haciendo falta, pero 615 ya no finge un verde (§3.3) |
| `C22-R` | pendiente | — |
| `C23-A` | pendiente | falta la lista XAG aplicable/no aplicable; el censo de pantallas ya está |
| `C23-B` | pendiente | D-11 (resoluciones y pantallas calificantes) y ventana exclusiva |
| `C23-H` | **bloqueado** | persona real: `C23.md:8` no admite un agente simulando persona |
| `C23-R` | pendiente | — |
| `C24-A` | **bloqueado** | `N-05`: no hay preset de exportación **ni plantillas de la versión instalada** (§10.2); y D-9 (plataformas aprobadas) |
| `C24-B`, `C24-C`, `C24-R` | pendientes | dependen de `C24-A` |

### 4.4 Tareas que se agregan

Las cuatro primeras ya tienen número en `TODO.md`; las trece restantes
(`T-N05`…`T-N17`) son propuestas de esta consolidación y el padre las renumera.
Son etiquetas de este informe, **no tareas del catálogo del paquete** (§4.5).

| tarea | ciclo | qué cierra | dependencia |
|---|---|---|---|
| **615** (existente) | C23 | la familia `franja_pixeles` deja de autosaltearse: o mide con ventana o el modo equivocado pasa a `NO_MEDIDA` | ventana; `SelfTest.Hud.cs:3448-3499` |
| **621** (existente) | C19 |
| **622** (existente) | transversal | cada corrida deja stdout, stderr, código y SHA | ninguna; es precondición de evidencia de C19-C24 (`REGLAS.md:8`) |
| **623** (existente) | C21 | la prueba de pantallas escribe en directorio aislado y por `PlayerFile` | ninguna; es precondición de `C21-B` |
| `T-N05` | C21 | lector de `.bak` con los tres casos y política de anuncio (`PRE19-P.md:138-156`) | D-1 |
| `T-N06` | C24 | preset real de exportación y plantillas de la misma versión de Godot | D-9 |
| `T-N07` | C19 | fila de especificación o contrato de producto para D-04, D-09 y D-10 | D-7 |
| `T-N08` | C19 | guarda de `GravityAtRadius` con su prueba de `r → 0` | ninguna |
| `T-N09` | C19 | extender `T-C14-12` con el cruce de esfera de influencia a warp máximo (R16) | ninguna |
| `T-N10` | C21 | `GameSettingsStore.Load` no deja salir `UnauthorizedAccessException` | ninguna |
| `T-N11` | C21 | bloques `WorldSave` y `TutorialSave` con versión, o declarados sin ella | D-1 y R44 |
| `T-N12` | C19 | guarda del catálogo contra `PIEZAS-REALES` (era `T-C14-07`) | D-3 |
| `T-N13` | C24 | fotos vencidas: `C12-ACEPTACION.md` (1080/129/27), `PROGRESO.md:1499-1503` (1063/127/27), `COLA-UNIDADES.md` (632 y 26 contra 28) y el desglose del `README` | ninguna |
| `T-N14` | C24 | `INTERMITENTE-C18`: captura y decisión | 622 |
| `T-N15` | C24 | estado del supervisor y forma de reanudar, en artefacto y no en prosa | ninguna |
| `T-N16` | C21 | `piezas.json`: declarar formato sin ruta viva o conectarlo | ninguna |
| `T-N17` | C23 | foco, navegación por teclado y entrada real: construir el bloque `FOCUSTEST` de §6.6.1 y medirlos con ventana —hoy el criterio queda `NO_MEDIDO` porque el bloque no existe— o declararlos fuera de alcance con decisión del propietario | ventana; ninguna |

Al `c2d2de0` ya están entregadas **615, 621 y 622** (`TODO.md:743,749,750`);
**623 sigue abierta** (`TODO.md:751`); las trece `T-N*` siguen propuestas, y
`T-N10` —con `T-C14-14`— es etiqueta de este inventario, no una tarea del catálogo
del paquete (§4.5).

### 4.5 `T-N10` y `T-C14-14`: etiquetas internas de este inventario (ítem 643)

`PRE19-R2 §8.9` midió, con razón, que `plan/TAREAS.json` tiene **29 IDs y ninguno
`T-*`**, mientras §8.1 usa `T-C14-14` y `T-N10` como destinos. **El catálogo del
paquete no las contiene y no se modifica:** las dos son **etiquetas internas de este
inventario**, para unidades que el paquete no nombra, y se declaran como tales.

| etiqueta | ciclo | unidad que nombra | dónde nace |
|---|---|---|---|
| `T-C14-14` | C21 | round-trip de una flota con el orden verificado por índice (`R21`) | `PRE19-E.md:75`, que ya la citaba |
| `T-N10` | C21 | `GameSettingsStore.Load` no deja salir `UnauthorizedAccessException` (`R43`/`N-09`) | `PRE19-F` y `PRE19-P` nombran la unidad; §1 la usa para el par |

Que sean etiquetas y no objetos del catálogo tiene dos consecuencias, y se dicen
enteras:

1. **No llevan dependencia, recursos ni decisiones**, porque no son filas del
   catálogo y el catálogo no se toca. Cuando una de estas unidades se dé de alta, la
   arista la pone el alta: `C21-A` declara `PRE19-R`, y una unidad con
   `dependencias: []` quedaría elegible antes de `C18-ACEPTADO`, que es lo que
   prohíben `INVENTARIO.md:2` («sólo lectura hasta que se confirme la puerta de
   C18») y el campo `nota` del catálogo. No es una suposición: al probarlo, dos casos
   del paquete devolvieron `['T-C14-14', 'T-N10'] != []`
   (`test_v32.Despacho.test_recorrido_29` y
   `test_adversarial.SimulacionCatalogo.test_recorrido_catalogo`).
2. **La trazabilidad de §8.1 no depende de que el catálogo las tenga.** Cada fila de
   §8.1 nombra la unidad que la cierra y el ciclo; el alta en el catálogo es del
   padre, y hasta entonces son destinos internos de PRE19.

**Lección del 643, que queda escrita:** un catálogo con invariantes propios no se
edita para que quepa un documento. Aceptar dos tareas exigía cambiar la aserción de
cantidad (`pruebas/test_v32.py:46`) y el manifiesto de hashes del paquete, es decir
adaptar la regla al trabajo en vez del trabajo a la regla; **si una unidad no existe
en el catálogo, se declara etiqueta interna y se dice**.

---

## 5. Decisiones del propietario

Sólo se piden las que cambian contrato de datos, producto o alcance. Ninguna de
estas filas es un defecto de código: son dos doctrinas incompatibles o una
elección de producto (`CIERRE_C18_Y_TRASPASO.md:14`). **Ninguna decisión de esta
sección está tomada.**

### D-1 · R20 — política de versiones de los once lectores

Medido: 7 lectores por igualdad, 2 por rango, 1 heredado y 1 sin control
(`PRE19-P.md:36`). Subir `CurrentVersion` en los siete de igualdad rompe el
archivo viejo por diseño, y eso ya tiene dos consecuencias reproducidas: **B1**
(pérdida propia: `carrera.json` v1 rechazado se reescribe sobre la carrera nueva)
y **B2** (pérdida ajena: subir `sistema.json` deja `partida.json` apuntando a un
cuerpo inexistente) (`PRE19-P.md:177-182`).

| opción | consecuencia |
|---|---|
| (a) unificar en la doctrina de `SaveGame` (rango con piso inmóvil) | ningún archivo del jugador deja de abrirse al actualizar; exige escribir la lectura del formato viejo en siete lectores |
| (b) unificar en igualdad | cada subida es una rotura declarada; la recuperación depende del `.bak`, que desde 626 sí tiene lector con cuarentena, así que la rotura deja de ser pérdida pero sigue siendo rotura |
| (c) dejarlo por archivo y exigir la tabla y los tres bordes probados | cierra la documentación y el hueco de prueba; **no impide** B1/B2 si alguien sube una versión |

**Recomendación:** (c) como contrato inmediato, con una regla adicional que
convierte (a) en obligación para la próxima subida de cada archivo: el piso no
se mueve y el lector nuevo tiene que abrir el archivo viejo. No migra nada hoy,
no rompe ninguna partida existente y deja B1/B2 impedidos por regla y por prueba
de borde. Coste: siete pruebas de borde y una tabla, que es justo `C21-A`/`C21-B`.

### D-2 · R32 — qué parte de `game/` se prueba sin motor

Medido: `Ors.Core.Tests` referencia sólo `src/Ors.Core` (`Ors.Core.Tests.csproj:18`),
no hay `InternalsVisibleTo` en ningún `.csproj`, y ocho decisiones de
persistencia y carrera viven en `game/` sin prueba ejecutable
(`PRE19-P.md:252-269`). Cuatro de esas ocho son `internal static` y cuatro
`private`.

| opción | consecuencia |
|---|---|
| (a) proyecto `Ors.Game.Tests` con `Godot.NET.Sdk` e `InternalsVisibleTo` | prueba las ocho sin motor; mete el SDK de Godot en la suite y en cada corrida |
| (b) mover a `Ors.Core` las decisiones puras y probarlas donde ya se prueba todo | `game/` queda como cableado; **cambia API pública** que `game/` consume y por eso el contrato exige consulta (`CONTRATO-HANDOFF.md:45-50`) |
| (c) aceptar que la persistencia de `game/` se pruebe sólo en escena | cuesta una escena por vez y deja R34/R35 bloqueadas |

**Recomendación:** (b), por fases y sólo con las decisiones puras (la unión de
`PRE19-P.md:252-263` y `PRE19-J.md:286-296`: `LoadCareerProgress`,
`LoadChallengeProgress`, `WorldForStart`, `LoadSolarSystem`, `TutorialsForStart`,
`Hub.Reload`, `FlightIncome.Observe`, `SpawnState`); lo que depende del
framebuffer o del árbol de nodos se queda en escena. Es la única opción que
desbloquea R34 y R35 sin arrastrar el SDK de Godot a `dotnet test`.

### D-3 · R09 — qué variante de referencia se fija en las cuatro piezas con variantes

**R09 no es una decisión de alineación y queda cerrada por medición; el catálogo
ya coincide 12 de 12.** `PRE19-J.md:237-265` sostiene que las doce divergencias
de
627 (`TODO.md:752,754`), así que esa parte no está en la tabla del propietario.
El catálogo se verificó **en este árbol**, fila por fila, contra el catálogo:

| pieza | magnitud | valor del documento | valor hoy |
|---|---|---|---|
| `probe_core` | masa seca | 0,2 t | **3,0** (`PartCatalog.cs:90`) |
| `tank_2x8` | masa seca | 4,00 t | **5,00** (`:150`) |
| `tank_2x8` | capacidad | 40,00 t | **45,00** (`:151`) |
| `strut_1x4` | masa seca | 0,20 t | **1,6** (`:333`) |
| `battery_1x1` | masa seca | 0,08 t | **0,5** (`:600`) |
| `landing_leg` | masa seca | 0,10 t | **0,5** (`:585`) |
| `parachute_2x1` | masa seca | 0,12 t | **0,4** (`:521`) |
| `heat_shield_2x1` | masa seca | 0,35 t | **0,5** (`:569`) |
| `decoupler_2x1` | masa seca | 0,18 t | **0,4** (`:454`) |
| `docking_port_1x1` | masa seca | 0,10 t | **0,2** (`:656`) |
| `fairing_2x2` | masa seca | 0,15 t | **0,1057** (`:476`) |
| `strut_1x1` | masa seca | 0,06 t | **0,05** (`:318`) |

Doce de doce. Además el propio catálogo cita la corrección
(`PartCatalog.cs:148-149`, `:545`) y la prueba fija el efecto agregado: el premio
pasó de 196 a 198 créditos y el catálogo se cubre en 25 vuelos
(`CareerTests.cs:189-191`, `:238-241`).

**Lo que queda no es alineación, es otra cosa:** (i) el documento ya está
corregido por 625 y 627 —la parte documental de `R09` está cerrada—, y (ii) no
hay guarda automática (`T-C14-07`, hoy `T-N12`). Y queda **una decisión menor,
de forma y no de fondo**, que sí es del propietario: cuál es la fila de
referencia en las cuatro piezas donde la referencia ofrece variantes —
`landing_leg` (0,5 o 0,75;, `heat_shield_2x1` (masa
`width * 0.25`; `:245`), `fairing_2x2` (tres tamaños) y la correspondencia
geométrica de `strut_1x4` (`PRE19-J.md:252-259`).

| opción | consecuencia |
|---|---|
| (a) fijar la variante que el catálogo ya usa y declararla en la guarda | no cambia ninguna masa ni el premio: hoy son 198 créditos y el catálogo se cubre en 25 vuelos (`CareerTests.cs:189-191`) |
| (b) fijar la variante más liviana de la referencia | cambia la masa de cuatro piezas y con ella el premio y la cuenta de vuelos: obliga a re-medir `CareerTests` y `COBERTURA-PIEZAS.md`, y la guarda nace con otra cifra que nadie aprobó |
| (c) dejar las cuatro sin fila de referencia y guardar sólo el rango | la guarda no distingue una variante elegida de una masa mal escrita, que es justo lo que `T-N12` tiene que atrapar |

**Recomendación:** (a). No toca masas —todo cambio de masa mueve el premio
(`CareerRules.cs:117-122`)—, cierra `R09` del todo y deja la guarda de `T-N12`
con una fila de referencia verificable. El propietario puede subir la elección a
sus decisiones; la consolidación no la toma.

### D-4 · R18 y R25 — el EVA y `NoGravity`

El lector único aplica `NoGravity` a la nave, a la flotación y a los escombros
(`FlightSimulator.cs:408-419`), y el contacto con el suelo lo declara fuera por
diseño (`:432-436`). El único punto que lo esquiva es `EvaRules.cs:483`, que pide
`CurrentBody.GravityAt(member.Position)` directo: con la gravedad apagada el
tripulante sigue cayendo (`PRE19-E.md:73`).

| opción | consecuencia |
|---|---|
| (a) el EVA obedece `NoGravity` | una sola ley; hay que decidir qué pasa cuando el tripulante no tiene suelo debajo |
| (b) el EVA es inmune por diseño y se documenta | la casilla sigue mintiendo a medias y el diseño queda escrito |
| (c) no tocar | R25 no se puede cerrar; el paquete no admite P1 abierto al cierre |

**Recomendación:** (a), con prueba que combine EVA y `NoGravity`, que hoy no
existe (`PRE19-F.md:23`). R25 se cierra con la misma unidad.

### D-5 · 173 — publicación

Aplazada por el propietario el 29/11/2026 (0 de 5 decisiones). `TODO.md:307` y
`ACEPTACION.md:16` piden mantenerla APLAZADA o aportar autorización. **No hay
nada que decidir aquí**; se deja escrita para que el cierre de C24 no la trate
como deuda nueva.

### D-6 · D-03 — el enfriamiento con aire diverge 2,5×

La referencia sólo resta `Δt·(10 + 0,01·T)`; ORS suma además una exponencial de
`CoolingTau = 30` (`ThermalModel.cs:116,422-424`; `PRE19-F.md:147-150`). Es una
elección propia del producto: no está en ninguna fila de la especificación.

| opción | consecuencia |
|---|---|
| (a) alinear con la referencia (quitar la exponencial) | cambia el balance térmico en vuelo: es una decisión de producto, no una corrección |
| (b) conservarla y declararla divergencia deliberada | el documento deja de afirmar equivalencia; C19 puede medir el valor sin llamarlo desvío |
| (c) dejarlo como está | el documento y el código siguen contradiciéndose |

**Recomendación:** (b). No cambia el juego y cierra la contradicción documental:
la divergencia queda declarada como deliberada. El **valor** del equilibrio
(`C-08a`) se mide sin esta decisión —`ThermalModel.Equilibrium`
(`ThermalModel.cs:313-368`) no usa `CoolingTau`, que sólo entra en `Approach`
(`ThermalModel.cs:422`)—; lo que esta decisión habilita es la **trayectoria**
(`C-08b`, `C19-CAMPANAS.md:252-253`).

### D-7 · D-04, D-09 y D-10 — tres reglas físicas sin fila de especificación

1. **D-04:** el código descuenta `min(v_y·2.5, v·0.5)` de la velocidad efectiva
   antes del bonus y divide el bonus por esa velocidad, no por `v`
   (`ThermalModel.cs:333-348`); la especificación sólo tiene
   `bonus = min(v_y/v·2, 0,4)`.
2. **D-09:** la restitución del choque es `e = 0` por construcción
   (`VesselCollision.cs:130-139`); no hay constante ni fila.
3. **D-10:** al aterrizar se anula la velocidad (`FlightSimulator.cs:851-854`):
   no hay rebote ni conservación de la componente tangencial.

| opción | consecuencia |
|---|---|
| (a) escribir la fila que falta con el comportamiento actual | el contrato queda declarado, C19 mide contra él y no contra una equivalencia inventada |
| (b) cambiar el código para igualar la referencia | toca balance de calor y de choque: decisión de producto, no de medición |
| (c) dejarlo sin fila | C19 no puede presentar la restitución como equivalencia (`PRE19-F.md:235-236`) |

**Recomendación:** (a). C19 puede fijar `e = 0` como contrato del producto, pero
no como equivalencia; la fila es lo que separa una cosa de la otra.

### D-8 · C20 — objetivo de hardware y presupuesto de fotograma

`C20.md:6` prohíbe elegir 60 FPS sin aprobación y exige derivar el presupuesto de
`1000/FPS objetivo`; si no hay objetivo, sólo cabe **baseline etiquetado, no PASS
de producto**. Hoy no hay objetivo escrito y no hay instrumento de fotograma: la
GPU es integrada, sin VRAM fiable, y no existe captura de FPS
(`PRE19-M.md:111-117`).

| opción | consecuencia |
|---|---|
| (a) declarar este equipo como referencia y C20 como baseline etiquetado | no se puede declarar PASS de C20; el cierre queda condicionado y hay que registrar la deuda |
| (b) aprobar hardware objetivo y FPS, y construir el instrumento de fotograma | es la única vía a PASS de C20; exige una unidad de instrumentación y un equipo |
| (c) no ejecutar C20 | el ciclo queda incompleto y bloquea C24 |

**Recomendación:** (b) si el propietario puede nombrar equipo y FPS; si no, (a)
con la deuda escrita, porque (a) no produce PASS y el paquete no admite PASS
ficticio.

### D-9 · C24 — plataformas aprobadas y preset

`C24.md:6` exige confirmar plataforma, arquitectura y **preset real**; en el
árbol **no hay `export_presets.cfg`** (0 coincidencias) y `TODO.md` no menciona
exportación en ninguna línea.

| opción | consecuencia |
|---|---|
| (a) Windows x86_64 únicamente | una exportación, un entorno limpio, evidencia acotada a esa plataforma |
| (b) Windows y Linux | dos exportaciones y dos entornos limpios; no se puede presentar una como validación de la otra (`ACEPTACION.md:12`) |
| (c) declarar C24 bloqueado | no hay cierre |

**Recomendación:** (a), con el preset creado y las plantillas verificadas antes
de congelar el candidato. Es la plataforma donde se midió toda la ventana de C08
(`PRE19-J.md:353-364`) y la del entorno declarado en §7.1.

### D-10 · C22 — qué misiones son obligatorias

`C22.md:6` prohíbe exigir Luna, alunizaje o regreso si no existen;
`PRE19-J.md:42-43` demuestra que no hay pantalla de fin de misión: el cierre es un
aviso de 5 s y `Funds +198`.

| opción | consecuencia |
|---|---|
| (a) las diez pantallas del camino mínimo (`PRE19-J.md:16-31`) más los tres desafíos y los dos tutoriales | cubre todo lo que el juego tiene y obliga a ventana real en tres escenas |
| (b) sólo el camino mínimo hasta el aterrizaje | más barato; deja desafíos y tutoriales sin E2E |
| (c) todo lo anterior más flota y bases | agrega flujos que ninguna unidad recorrió nunca |

**Recomendación:** (a). No incluye nada que el juego no tenga y cubre las dos
asimetrías ya medidas: el amerizaje paga misión y no avanza el desafío
(`PRE19-J.md:80-84`), y el paso de desafío sólo se guarda con `F5` (`:137-139`).

### D-11 · C23 — alcance visual y validación humana

Medido: 5 resoluciones ofrecidas y 2 probadas en ventana; el hub, la tienda y el
hub sin carrera **nunca se vieron con ojo humano** (`PRE19-J.md:218-231`,
`:353-364`).

| opción | consecuencia |
|---|---|
| (a) calificar en 1280x720 y 1920x1080, y agregar filas de ventana para hub y tienda | usa lo que ya tiene medición y cubre lo nuevo; deja 1600x900, 2560x1440 y 3840x2160 fuera |
| (b) exigir las cinco resoluciones | tres no tienen medición ni, para 3840, pantalla donde verificarlas |
| (c) aplazar C23-B | bloquea el cierre |

**Recomendación:** (a), más C23-H con el propietario como participante real; si
no está disponible, excepción expresa con deuda y **sin PASS**
(`C23.md:8,14`).

### D-12 · C20 y C24 — qué renderer describe el proyecto

Hasta el 642 esta decisión vivía sólo en `TODO.md:767` (ítem 641), que no es el
registro que lee la puerta: `INVENTARIO.md:25` pide «decisiones
aprobadas/pendientes» en la salida de PRE19 y `INVENTARIO.md:30` exige
registrarlas con ámbito exacto. Medido en §10.2: `project.godot:17` declara
`config/features=PackedStringArray("4.7", "C#", "Forward Plus")` y `:32` declara
`renderer/rendering_method="gl_compatibility"`. Godot guarda en `features` el
renderer con el que se creó el proyecto, así que las dos líneas no describen el
mismo motor. La contradicción cambia C20 y C23 enteros porque fija contra qué
backend se miden el fotograma y la puerta de píxeles.

| opción | consecuencia |
|---|---|
| (a) dejar `gl_compatibility` y corregir la lista `features` | no mueve ninguna medición: es el método con el que se midió la ventana de C08 y el que corre sobre la Iris Xe integrada; el cambio es una línea de `project.godot` y una prueba de que el proyecto arranca |
| (b) pasar a Forward Plus y corregir el método | cambia el backend de toda medición gráfica: C20, C23 y la puerta de píxeles se re-miden en una GPU integrada sin VRAM fiable (`PRE19-M.md:27-29`), y C24 vuelve a ligar su manifiesto |
| (c) dejarlo sin decidir | C20 no puede registrar el renderer entre las condiciones de su medición (`C20.md:6`) y C24 hereda la contradicción sin declararla |

**Recomendación:** (a). No toca `game/Scripts` ni ninguna cifra: sólo deja la
lista `features` describiendo el método que el proyecto usa. La elección es del
propietario; la consolidación no la toma, igual que en `D-3`. La fila del
`TODO.md:767` sigue siendo el registro de trabajo, pero ya no es el único.

---

## 6. Criterios congelados

No se inventa ningún umbral. Donde el protocolo exige un valor aprobado y no lo
hay, se deja dicho: eso es un bloqueo, no un criterio. El **autor y la aprobación**
que `INVENTARIO.md:21` pide por criterio están en §6.8, uno por uno; hoy no hay
ninguno aprobado.

### 6.1 Puerta común a los seis ciclos

| criterio | fuente |
|---|---|
| Un ciclo requiere sus requisitos obligatorios, sus evidencias, **revisión de un autor distinto** y resolución de defectos | `ACEPTACION.md:2` |
| Excepción no equivale a PASS; una omisión no es un verde | `ACEPTACION.md:2,17` |
| P0/P1 confirmados y abiertos impiden el cierre técnico y no se reclasifican | `ACEPTACION.md:2`; `REGLAS.md:5` |
| Al cierre, `no_medidas = 0` y `suites_pendientes = 0`; `casos_auditados + casos_no_auditados` cubren el universo descubierto | `ACEPTACION.md:22` |
| 615 exige resolución, no excepción | `ACEPTACION.md:22` |
| Cada corrida registra SHA, entorno, comando, código de salida, inicio y fin UTC, autor y revisor | `REGLAS.md:8` |
| Un exit 0 no prueba el éxito; no se mezclan recuentos de ejecuciones distintas | `REGLAS.md:8` |
| Ningún agente aprueba su propia contribución | `REGLAS.md:2` |

### 6.2 C19 — precisión física

- **PASS** si todos los requisitos físicos obligatorios cumplen el criterio
  **predeclarado** y los defectos están resueltos (`C19.md:15`).
- Tolerancia: la **derivada** en `PRE19-F.md:212-227` para cada campaña (por
  ejemplo `5·T·dt·μ²/rp⁴` para la energía, `ΔT/T ≤ (3/2)·(cota de energía)/|ε|`
  para el período, 1e-12 relativa en el álgebra pura). No se ajusta después de
  ver la campaña (`INVENTARIO.md:21`).
- El oráculo externo no copia el integrador ni constantes del producto
  (`C19.md:6`); el orden teórico no se exige si hay eventos (`C19.md:10`).
- **No es PASS:** medir la forma y llamarlo valor; presentar `e = 0` como
  equivalencia sin fila (D-7); usar
  tolerancias mientras esté vencido (`N-01`; `PRE19-F.md:240-241`).
- Se reutiliza C14 y no se repiten sus propiedades (`C19.md:15`).

### 6.3 C20 — rendimiento y fluidez

- **PASS** exige objetivo aprobado, condiciones comparables y límites cumplidos;
  no se extrapola a hardware no probado (`C20.md:13`).
- El presupuesto de fotograma se deriva de `1000/FPS objetivo`; **no se elige 60
  FPS** sin aprobación (`C20.md:6`).
- Tres repeticiones como punto de partida, ampliables si la dispersión impide
  concluir; la campaña y la estadística se fijan antes del resultado calificante
  (`C20.md:8`).
- No se mide con builds, `dotnet` ni Godot ajenos en paralelo (`C20.md:18`).
- **No es PASS:** un contador no disponible leído como cero (`C20.md:10`); una
  sola corrida presentada como campaña calificante (`C20.md:8`).

### 6.4 C21 — resistencia y recuperación

- **PASS** con campaña autorizada **completada** y todos los criterios de
  recuperación y estabilidad aprobados, sin P0/P1 abiertos (`C21.md:14`).
- Antes de provocar fallos: canario de ruta y aislamiento real de `user://`
  comprobado; **si no se puede aislar, la campaña se bloquea** (`C21.md:6`).
- Duración y escalado corto → medio → prolongado, con presupuesto aprobado
  (`C21.md:8`); tiempo real y simulado se registran por separado.
- Atomicidad y durabilidad ante corte eléctrico se declaran por separado: **no se
  afirma durabilidad si sólo se simula terminación de proceso** (`C21.md:11`).
  `PlayerFile` fuerza el contenido, no el directorio (`PlayerFile.cs:226-239`:
  `FileOptions.WriteThrough` y `Flush(flushToDisk: true)`).
- Estabilidad de memoria se mide por tendencia tras calentamiento, no por picos
  (`C21.md:8`).
- No se ejecuta junto a C20 en el mismo host (`C21.md:14`).

### 6.5 C22 — misiones completas

- **PASS** cuando **cada misión obligatoria declarada** pasa, incluidos los
  recorridos reales con ventana cuando aplican (`C22.md:13`).
- Un escenario omitido por falta de ventana es **bloqueo, no PASS** (`C22.md:13`).
- Una familia autoomitida no acredita ejecución; si la escena requiere dibujo,
  sólo la ventana real la acredita (`C22.md:17`).
- Cada caso fija escena inicial, configuración, seed, entradas, reloj,
  checkpoints, criterio de éxito y timeout, y verifica que la prueba detecta un
  checkpoint fallido (`C22.md:10`).

### 6.6 C23 — jugabilidad, interfaz y accesibilidad

- **PASS** automático y heurístico con todos los requisitos obligatorios
  aprobados; la parte humana es PASS humano real o
  `EXCEPCION_AUTORIZADA` por el propietario con deuda registrada (`C23.md:8,14`;
  `ACEPTACION.md:4`).
- **PASS automático no equivale a jugabilidad validada por personas**
  (`C23.md:14`).
- Puerta gráfica: instrumento que dibuja y mide después del render, con
  `nave_px > 0`, `tapada = False` y `mapa_banda = True` en los escenarios
  aprobados, y 0 errores del motor (`C23.md:19`).
- **Una ejecución headless o autoomitida es `NO_MEDIDA`** (`C23.md:19`);
  «sólo 0 ERROR» no basta.
- Sin C20 concurrente en el mismo host (`C23.md:11`).

#### 6.6.1 Foco, navegación por teclado y entrada real (ítems 635 y 643)

`C23.md:6` los pone en la capa **automática** («recorridos UI, **foco/teclado**,
botones, mensajes, escalado…») y `C23.md:7` los repite en la heurística XAG
(«foco, navegación, input»). `PRE19-J.md:440` los midió como no probados; esta
consolidación no los convertía ni en criterio ni en exclusión justificada, y eso
es un hueco de la puerta, no una omisión menor.

Medido en `c2d2de0`:

| comprobación | resultado | comando |
|---|---|---|
| manejo de entrada en las pantallas de navegación | **ausente**: ni `Menu.cs` ni `Hub.cs` definen `_Input`, `_UnhandledInput` ni `_GuiInput` | `Select-String` sobre los dos archivos con `_Input\(\|_UnhandledInput\(\|_GuiInput\(` → `0` |
| foco declarado en las escenas | **ausente**: `0` coincidencias de `focus_neighbor`, `focus_mode` o `shortcut` en las cuatro escenas de `game/Scenes` | ídem sobre `*.tscn` → `0` en 4 archivos |
| foco por código | **ausente en las pantallas de navegación**: los únicos tres manejadores de entrada de `game/Scripts` son `Editor.cs:1164` (el ayudante `PressKey`, que llama a `_UnhandledInput`), `Editor.cs:2416` y `Main.cs:1005`, y los dos últimos son `_UnhandledInput` de escena de juego | `Select-String` sobre `game/Scripts` con `_UnhandledInput\(\|_GuiInput\(\|_Input\(` → **3**, todas `_UnhandledInput`; el patrón `GrabFocus\|ui_accept\|ui_focus` → **0** en 37 archivos |

La tercera fila citaba antes el patrón `GrabFocus|ui_accept|ui_focus` como fuente
de las tres líneas de `Editor.cs` y `Main.cs`: ese patrón devuelve **0**
coincidencias, y las tres líneas son `_UnhandledInput`. La conclusión es más
fuerte de lo que decía la fila —no hay foco por código en ninguna parte del
juego— pero la cita no correspondía a su comando (`PRE19-R2.md:171-177`).

**Clasificación: obligatorio y hoy sin instrumento ni exclusión**, así que lleva
tarea —`T-N17`— con criterio medible en lugar de quedar fuera.

**Estado del criterio: `NO_MEDIDO`, declarado.** El instrumento que el criterio
nombra **no existe**: `FOCUSTEST` da **0 coincidencias** en `src/`, `game/`,
`tests/` y `tools/`, contando `*.cs`, `*.ps1` y `*.md`. Todo lo que hay en el árbol
es prosa que lo describe —este archivo, `PRE19-R3.md` y `TODO.md:782`—, no código
ejecutable, y por eso no cuenta como instrumento. La unidad que lo implementaría
es **`T-N17`** (§4.4), hoy etiqueta interna de este inventario y no fila del
catálogo del paquete (§4.5). **Motivo del estado:** un criterio que promete un
instrumento inexistente se lee como medible y no lo es, mientras que un criterio
declarado no medido dice la verdad; hasta que el bloque exista, la fila de `T-N17`
vale `NO_MEDIDO` —como 615 en headless antes de `817072c`— y no verde.

**Instrumento de `T-N17`, a construir.** Extender `--menu-test` y `--hub-test` —las
dos banderas ya corren en la puerta (`verify.ps1:235`, `:277`), y las dos escenas
construyen sus botones por código (`Menu.cs:107-113`: siete en la columna
principal; `Hub.cs:248-253`: cuatro)— con un bloque `FOCUSTEST` que inyecte
`InputEventKey` por el circuito normal (`Input.ParseInputEvent`) y registre, por
pantalla y por tecla: `pantalla`, `tecla`, `foco_antes`, `foco_despues`,
`pantalla_despues`, `errores` y `foco_ok`. Con ventana. En `--headless` imprime
`FOCUSTEST NO_MEDIDA` y no cuenta como verde, igual que 615
(`SelfTest.Hud.cs:3683`).

**Criterio medible, congelado para cuando el instrumento exista (`VENTANA`,
1280×720, `project.godot:22-24`).** Para `Menu.tscn` y `Hub.tscn`, las tres
condiciones siguientes; la evidencia es la línea `FOCUSTEST` y el código de salida
es 0 sólo si las tres se cumplen. **Hoy las tres están no medidas: no hay ninguna
línea `FOCUSTEST` que las registre.**

1. **foco inicial**: en el primer fotograma después de `_Ready`,
   `GetViewport.GuiGetFocusOwner` no es nulo y es un botón de esa pantalla,
   que el registro nombra por su texto;
2. **recorrido completo**: una pulsación `ui_down` por botón habilitado —siete en
   el menú y cuatro en el hub, menos los deshabilitados, como «Reanudar» sin
   partida (`Hub.cs:250`)— lleva el foco por todos sin repetir ninguno y termina
   en el primero con el mismo número de pulsaciones `ui_up`; un solo
   `foco_despues == foco_antes` falla la corrida;
3. **activación**: `ui_accept` sobre el primer botón produce la transición
   declarada —`menu.build` → `res://Scenes/Editor.tscn`, y «Construir» →
   `res://Scenes/Editor.tscn` (`Hub.cs:258`)— y la línea registra
   `pantalla_despues` con esa ruta.

Lo que **no** es criterio: gamepad, IME y repetición de tecla se registran en la
misma línea (`gamepad=`, `ime=`, `echo=`) y se declaran `no_medido` cuando no hay
dispositivo conectado. Contarlos como fallo inventaría un requisito que
`C23.md:7` no pide; contarlos como verde repetiría el error de 615. Si el
propietario decide que la navegación por teclado no es requisito del producto, la
fila pasa a **no aplicable con la razón demostrada** y la excepción se registra;
lo que no se admite es dejarla sin criterio ni motivo, como estaba.

### 6.7 C24 — exportación y aceptación final

- **PASS** sólo con distribución exacta ejecutada y validada en entorno objetivo
  limpio, puerta integral y revisión independiente (`ACEPTACION.md:4`).
- No se declara PASS si falta exportación, ejecución o regresión final; C18 y
  headless no sustituyen el binario (`C24.md:12`).
- Inventario completo de ficheros con SHA256, no sólo el ejecutable
  (`C24.md:9`); omitidas nunca presentadas como verdes.
- Regresión integral sobre el SHA exacto, con recuentos generados desde la misma
  ejecución (`C24.md:9`; `REGLAS.md:8`).
- Los P0/P1 confirmados no se exceptúan; cada deuda heredada se resuelve o se
  acepta explícitamente, 615 incluido, que ya está cerrado en `c2d2de0`
  (`C24.md:17`; `ACEPTACION.md:22`; §3.3).
- Si el SHA cambia, se reabre C24 y las puertas afectadas (`C24.md:12`).

### 6.8 Autor y aprobación por criterio congelado (`INVENTARIO.md:21`)

`INVENTARIO.md:21` exige que **cada criterio congelado** tenga métrica, unidad,
objetivo/tolerancia, condiciones, justificación, fuente, **autor y aprobación**;
`C19.md:15` lo repite para la tolerancia de C19. Los seis primeros campos están
en el criterio que referencia cada fila; los dos últimos no existían en ningún
bloque de §6 y se registran acá, uno por criterio.

**Los treinta y nueve criterios están sin aprobación.** No es una tabla de
relleno: es el estado real y el hallazgo. El único aprobador admitido es el
propietario, porque `REGLAS.md:2` prohíbe que un agente apruebe su propia
contribución y todos los autores registrados son agentes de esta fase o el texto
del paquete. Donde el autor es el paquete, **no hay nombre de persona registrado
en el repositorio**: eso también es un dato y no un hueco de esta unidad. Mientras
falte esa aprobación, `C19-B` no puede presentar la tolerancia como «congelada **y
aprobada**» (`C19.md:15`), y C20, C21 y C23 no pueden declarar PASS aunque midan.

| # | criterio | autor | aprobación |
|---|---|---|---|
| 6.1-1 | requisitos, evidencias, revisión de autor distinto y resolución de defectos | paquete V3.2 (`ACEPTACION.md:2`) | **pendiente** — propietario |
| 6.1-2 | la excepción no equivale a PASS y la omisión no es un verde | paquete V3.2 (`ACEPTACION.md:2,17`) | **pendiente** — propietario |
| 6.1-3 | P0/P1 confirmados y abiertos impiden el cierre y no se reclasifican | paquete V3.2 (`ACEPTACION.md:2`; `REGLAS.md:5`) | **pendiente** — propietario |
| 6.1-4 | al cierre `no_medidas = 0` y `suites_pendientes = 0` | paquete V3.2 (`ACEPTACION.md:22`) | **pendiente** — propietario |
| 6.1-5 | 615 exige resolución, no excepción | paquete V3.2 (`ACEPTACION.md:22`) | **pendiente** — propietario |
| 6.1-6 | registro por corrida: SHA, entorno, comando, código, inicio y fin UTC, autor y revisor | paquete V3.2 (`REGLAS.md:8`) | **pendiente** — propietario |
| 6.1-7 | un exit 0 no prueba el éxito y no se mezclan recuentos | paquete V3.2 (`REGLAS.md:8`) | **pendiente** — propietario |
| 6.1-8 | ningún agente aprueba su propia contribución | paquete V3.2 (`REGLAS.md:2`) | **pendiente** — propietario |
| 6.2-1 | PASS sólo con todos los requisitos físicos obligatorios y defectos resueltos | paquete V3.2 (`C19.md:15`) | **pendiente** — propietario |
| 6.2-2 | tolerancia derivada por campaña (`5·T·dt·μ²/rp⁴`, `ΔT/T ≤ (3/2)·cota/\|ε\|`, `1e-12`) | `PRE19-F §4` (`:212-227`) | **pendiente** — propietario |
| 6.2-3 | oráculo externo que no copia el integrador; orden teórico no exigible con eventos | paquete V3.2 (`C19.md:6,10`) | **pendiente** — propietario |
| 6.2-4 | no es PASS: medir la forma y llamarlo valor, `e = 0` como equivalencia sin fila, tolerar con `AERO-TERMICA` vencido | `PRE19-I` (624/635), desde `PRE19-F.md:235-241` | **pendiente** — propietario |
| 6.2-5 | se reutiliza C14 y no se repiten sus propiedades | paquete V3.2 (`C19.md:15`) | **pendiente** — propietario |
| 6.3-1 | PASS con objetivo aprobado, condiciones comparables y sin extrapolar hardware | paquete V3.2 (`C20.md:13`) | **pendiente** — propietario |
| 6.3-2 | presupuesto de fotograma derivado de `1000/FPS objetivo`; no se elige 60 FPS | paquete V3.2 (`C20.md:6`) | **pendiente** — propietario |
| 6.3-3 | tres repeticiones y campaña fijada antes del resultado calificante | paquete V3.2 (`C20.md:8`) | **pendiente** — propietario |
| 6.3-4 | sin builds, `dotnet` ni Godot ajenos en paralelo | paquete V3.2 (`C20.md:18`) | **pendiente** — propietario |
| 6.3-5 | no es PASS: un contador no disponible leído como cero, o una sola corrida | paquete V3.2 (`C20.md:8,10`) | **pendiente** — propietario |
| 6.4-1 | PASS con campaña autorizada completada y sin P0/P1 abiertos | paquete V3.2 (`C21.md:14`) | **pendiente** — propietario |
| 6.4-2 | canario de ruta antes de provocar fallos; si no se aísla, la campaña se bloquea | paquete V3.2 (`C21.md:6`) | **pendiente** — propietario |
| 6.4-3 | duración corto → medio → prolongado con presupuesto aprobado; tiempo real y simulado separados | paquete V3.2 (`C21.md:8`) | **pendiente** — propietario |
| 6.4-4 | atomicidad y durabilidad declaradas por separado; `WriteThrough` no es durabilidad de directorio | paquete V3.2 (`C21.md:11`) + medición `PlayerFile.cs:226-239` | **pendiente** — propietario |
| 6.4-5 | memoria por tendencia tras calentamiento; sin C20 en el mismo host | paquete V3.2 (`C21.md:8,14`) | **pendiente** — propietario |
| 6.5-1 | PASS cuando pasa cada misión obligatoria declarada | paquete V3.2 (`C22.md:13`) | **pendiente** — propietario |
| 6.5-2 | un escenario omitido por falta de ventana es bloqueo, no PASS | paquete V3.2 (`C22.md:13`) | **pendiente** — propietario |
| 6.5-3 | una familia autoomitida no acredita ejecución | paquete V3.2 (`C22.md:17`) | **pendiente** — propietario |
| 6.5-4 | cada caso fija escena, configuración, seed, entradas, reloj, checkpoints, éxito y timeout | paquete V3.2 (`C22.md:10`) | **pendiente** — propietario |
| 6.6-1 | PASS automático y heurístico con los requisitos obligatorios aprobados | paquete V3.2 (`C23.md:8,14`) | **pendiente** — propietario |
| 6.6-2 | PASS automático no equivale a jugabilidad validada por personas | paquete V3.2 (`C23.md:14`) | **pendiente** — propietario |
| 6.6-3 | puerta gráfica post-render: `nave_px > 0`, `tapada = False`, `mapa_banda = True`, 0 errores | paquete V3.2 (`C23.md:19`) + instrumento de 615 | **pendiente** — propietario |
| 6.6-4 | una corrida headless o autoomitida es `NO_MEDIDA` | paquete V3.2 (`C23.md:19`) | **pendiente** — propietario |
| 6.6-5 | sin C20 concurrente en el mismo host | paquete V3.2 (`C23.md:11`) | **pendiente** — propietario |
| 6.6.1-1 | foco inicial, recorrido completo y activación por teclado en `Menu.tscn` y `Hub.tscn`; **estado del criterio `NO_MEDIDO`: el bloque `FOCUSTEST` no existe (0 coincidencias en `src/`, `game/`, `tests/` y `tools/`)** | `PRE19-I` (criterio e instrumento nuevos en 643; el estado no medido, declarado en 657, §6.6.1) | **pendiente** — propietario |
| 6.7-1 | PASS sólo con distribución exacta validada en entorno limpio y revisión independiente | paquete V3.2 (`ACEPTACION.md:4`) | **pendiente** — propietario |
| 6.7-2 | sin exportación, ejecución o regresión final no hay PASS; C18 y headless no sustituyen el binario | paquete V3.2 (`C24.md:12`) | **pendiente** — propietario |
| 6.7-3 | inventario completo con SHA256 de cada fichero; omitidas nunca verdes | paquete V3.2 (`C24.md:9`) | **pendiente** — propietario |
| 6.7-4 | regresión integral sobre el SHA exacto con recuentos de la misma ejecución | paquete V3.2 (`C24.md:9`; `REGLAS.md:8`) | **pendiente** — propietario |
| 6.7-5 | los P0/P1 no se exceptúan y la deuda heredada se resuelve o se acepta | paquete V3.2 (`C24.md:17`; `ACEPTACION.md:22`) | **pendiente** — propietario |
| 6.7-6 | si el SHA cambia, se reabre C24 y las puertas afectadas | paquete V3.2 (`C24.md:12`) | **pendiente** — propietario |

Hay criterios a los que además les falta el objetivo o las condiciones, y no por
redacción: **6.3-2** no tiene FPS objetivo (`D-8`), **6.4-3** no tiene duración
aprobada —`TAREAS.json` liga `C21-C` a `presupuesto_resistencia`, decisión que no
figura entre `D-1`…`D-12`— y **6.6-1** no puede enumerar «los requisitos
obligatorios aprobados» mientras `C23-A` no escriba la lista XAG (§4.3). Los
otros treinta y seis tienen métrica, unidad y objetivo en §6.1-§6.7; lo que les
falta es la firma.

Del 6.1-6 al 6.1-8 son reglas de método y no umbrales, y quedan `pendiente`
igual: `INVENTARIO.md:21` no distingue las dos clases y aprobarlas es una firma,
no una medición.

---

## 7. Recursos y presupuestos

### 7.1 Hardware real (medido con WMI, `PRE19-M.md:18-32`)

| componente | valor |
|---|---|
| CPU | Intel Core i7-1165G7 @ 2,80 GHz, **4 físicos / 8 lógicos** |
| RAM | **11,65 GB** totales; 1,64–2,14 GB libres al medir |
| GPU | Intel Iris Xe **integrada**, sin VRAM dedicada fiable |
| SO | Windows 11 Home 10.0.26200, 64 bits |
|.NET | SDK 10.0.301 y 8.0.404; runtime 8.0.11 (`net8.0`) |
| Godot | **4.7.2.stable.mono.official.ed1daf0bf**, edición.NET, binario *console* (medido con `--version`; §10.2) |

### 7.2 Ventana exclusiva

- **Una escena por vez en toda la máquina**: todos los worktrees comparten
  `%APPDATA%\Godot\app_userdata\Orbital Rocket Simulator`, y dos escenas en
  paralelo pisan `ajustes.json`, `partida.json`, `desafios.json` y `carrera.json`
  (`CONTRATO-HANDOFF.md:90-98`). El 01/12/2026 se perdieron dos archivos por esa
  superposición.
- `HOST_MEDICION_EXCLUSIVA` excluye toda `CARGA_HOST` del mismo host, y
  `VENTANA` es exclusiva por sesión gráfica (`PARALELISMO.md:4`).
- C20 no convive con C21-C23 en el mismo host (`C20.md:12`; `C21.md:14`;
  `C23.md:11`).
- Máximo **5 plazas** de sesión (`PARALELISMO.md:3`); una campaña exclusiva
  reduce el paralelismo real a una.
- **`bin/obj`, `.godot` y `export/` están excluidos del control de versiones, y el
  aislamiento no depende de recordarlo:** `.gitignore:2` (`bin/`), `:3` (`obj/`),
  `:9` (`.godot/`) y `:11` (`export/`) los cubren, `git check-ignore -v` resuelve
  esas rutas a esas cuatro líneas y `git ls-files` devuelve **0** archivos con
  esos segmentos. Hoy el árbol no tiene ninguno de los tres directorios:
  `game/.godot/mono/temp/bin/Debug/Ors.Game.dll` **no existe**, y por eso una
  escena lanzada sin `dotnet build` queda viva para siempre
  (`CONTRATO-HANDOFF.md:82-89`). Los temporales van fuera del árbol y el registro
  de evidencias de 622 (`analisis/ejecuciones/`) está excluido a propósito
  (`.gitignore:35`): la evidencia por corrida vive en disco y **no** en el
  repositorio, así que quien la cite tiene que adjuntarla o nombrarla por carpeta.
- **Puertos: no aplica, con la razón medida.** Ni `src/Ors.Core` ni `game/Scripts`
  abren socket alguno — `0` coincidencias de `TCPServer`, `UDPServer`,
  `WebSocketPeer`, `StreamPeerTCP`, `HttpClient` o `SocketServer` en 149 archivos
  `.cs`— y ninguna campaña de C19-C24 los necesita. Se declara en vez de quedar
  sin mención, que es lo que `INVENTARIO.md:22` prohíbe.

### 7.3 Costos medidos y qué cabe en una sesión

| bloque | costo medido | fuente |
|---|---|---|
| build de la solución | 10,43 s | `PRE19-M.md:170` |
| suite del núcleo (1174 casos, 155 suites en `81a5e9c`; **1187 y 157** en `c2d2de0`) | 3,87–6,24 s, media 4,84 s | `PRE19-M.md:178-184` |
| escena `--perf-test` | 1,61 s de reloj | `PRE19-M.md:187-201` |
| puerta completa | build + suite + 28 verificaciones de escena, **120 s por escena** | `verify.ps1:141,233-281` |

Con esos números, la cota superior aritmética de una corrida completa de la
puerta es `10,43 + 6,24 + 28×120 = 3 376,67 s`, es decir **≈ 56 minutos**; es una
cota, no una predicción: 16 de las escenas no tienen tiempo medido
(`PRE19-M.md:237-238`). Las 28 escenas siguen siendo 28 en `c2d2de0`: 21 en
`$autotests`, 1 en `$perfiles` y 6 en `$escenasExplicitas` (`verify.ps1:233-281`).
Las cifras de reloj de esta tabla se midieron en `81a5e9c` y **no se re-midieron**
en el refresco; lo que sí se re-midió es el recuento: `dotnet test` sobre
`tests\Ors.Core.Tests\Ors.Core.Tests.csproj` informó `Superado: 1187, Omitido: 0`
y `Duración: 2 s`, que es el tiempo del runner y no incluye el build.

Lo que cabe con holgura en una sesión, medido: tres repeticiones de la suite
(~15 s), tres de `--perf-test` (~5 s) y un build (~10 s). Por tipo de campaña:

- **Sin ventana, cabe entero:** las campañas de C19 son propiedades dentro de la
  suite del núcleo, así que su costo es el de la suite medida más el de las
  pruebas nuevas; las repeticiones de baseline de C20 entran en segundos.
- **Con reserva de ventana, cabe una por vez:** las filas de C23-B y los
  recorridos de C22-B, con el tope de 120 s por escena y la guarda de una escena
  por máquina.
- **No se puede presupuestar hoy:** C20-B (no hay instrumento de fotograma) y
  C21-C (no hay duración aprobada). No es falta de tiempo de sesión: es falta de
  instrumento y de decisión (`C20.md:6`; `C21.md:8`).

Una nota de contraste: `CONTRATO-HANDOFF.md:77` declara 26,5 s para «la
verificación completa» y 9,5 s para el núcleo, medidos el 29/11/2026. La medición
de hoy es más lenta y con más casos; prevalece la de `PRE19-M` por ser la más
reciente y por declarar su carga (`TIEMPOS-TANDA.md:165-167`).

---

## 8. Trazabilidad

Cada deuda con su tarea, su ciclo y la evidencia que la cierra. La columna
«evidencia» es lo que hay que poder mostrar, no lo que ya existe.

| deuda o riesgo | tarea | ciclo | evidencia esperada |
|---|---|---|---|
| R09 sin guarda automática (el documento quedó corregido por 625 y 627) | `T-N12` y 621-adyacente; la elección de variante es `D-3` | C19 | guarda que compara `PartCatalog` contra `PIEZAS-REALES` y falla al mover una masa |
| R16 cruce de esfera de influencia | `T-N09` (extiende `T-C14-12`) | C19 | salto a warp máximo cruzando la esfera, con oráculo y control negativo |
| R18 y R25 EVA con `NoGravity` | unidad de reparación tras D-4 | C19 | prueba que combina EVA y `NoGravity`; `EvaRules.cs:483` deja de esquivar el lector |
| R20 política de versiones | D-1, luego `C21-A`/`C21-B` | C21 | tabla de 11 lectores, tres bordes por lector con mensaje exacto |
| R32 `game/` sin `dotnet test` | D-2; la porción de persistencia se mide en `C21-A` y el resto se revisa en `C22` | C22 | pruebas de núcleo de las decisiones puras movidas, o bloqueo declarado por fila |
| R34 y R35 | dependen de R32 | C23 / C22 | medición de ancho por línea y del estado del editor |
| R44 campos obligatorios por versión | después de R20 | C21 | tabla de campos por archivo y versión |
| R36 enumeración por suite | `T-C16-03` | C24 | lista nominal de pruebas sin fila, **0 sin enumerar**; hoy hay **2 suites sin auditoría** (`PlayerFileBackupTests`, `PlayerFileQuarantineTests`) y `ACEPTACION.md:22` exige `suites_pendientes = 0` |
| R38 cifras a mano | `T-N13` | C24 | los cinco documentos con la cifra regenerada o el comando al lado |
| 615 píxeles autoomitidos | 615 | C23 | **cerrado por 817072c**: `nave_px > 0` con ventana y `NO_MEDIDO` en headless |
| 173 publicación | ninguna | C24 | sigue APLAZADA con su fecha |
| N-01 documento de calor vencido | 621 | C19 |
| N-02 corridas sin registro | 622 | transversal | **cerrado en `c2d2de0`**: `analisis/ejecuciones/<fecha>-<sha>/` con `ejecucion.txt`, `<paso>.stdout.txt` y `<paso>.stderr.txt` (`verify.ps1:506-520`, `:1307-1324`) |
| N-03 prueba de pantallas sobre archivos reales | 623 | C21 | directorio aislado y escritura por `PlayerFile`; el `.bak` del jugador intacto |
| N-04 `.bak` sin lector | `T-N05` | C21 | **cerrado por 626 y 629**: lector con cuarentena y prueba de que la copia sana sobrevive a un guardado (`PlayerFile.cs:106-118`) |
| N-05 sin preset de exportación | `T-N06` | C24 | preset aprobado y hash de la distribución completa |
| N-06 reglas físicas sin fila | `T-N07` | C19 | fila de especificación de D-04, D-09 y D-10 |
| N-07 `GravityAtRadius` sin guarda | `T-N08` | C19 | prueba de `r → 0` con la guarda de `1e-12` |
| N-08 mundo y tutoriales antes del control de versión | `T-N11` | C21 | `partida.json` con versión futura que no aplica mundo ni tutoriales |
| N-09 ajustes ilegibles por permisos | `T-N10` | C21 | prueba de acceso denegado que no tumba el arranque |
| N-10 `piezas.json` sin ruta viva | `T-N16` | C21 | constancia escrita del formato y de por qué no se conecta |
| N-11 `INTERMITENTE-C18` | `T-N14` | C24 | registro de la corrida o aceptación expresa con autorización |
| N-12 supervisor no auditable | `T-N15` | C24 | estado, identificador y forma de reanudar en artefacto |
| foco, teclado y entrada real (§6.6.1) | `T-N17` | C23 | **`NO_MEDIDO` declarado mientras el instrumento no exista**: `FOCUSTEST` da 0 coincidencias en `src/`, `game/`, `tests/` y `tools/`, así que hoy no hay línea que medir y la fila no es verde. Cuando `T-N17` construya el bloque: con ventana, `FOCUSTEST` sobre `Menu.tscn` y `Hub.tscn` con foco inicial no nulo, recorrido completo de los botones habilitados sin repetir ninguno y activación con transición declarada, `foco_ok=True` y código 0; en `--headless`, `NO_MEDIDA` no cuenta como verde; o decisión del propietario que lo declara no aplicable con su razón |

### 8.1 Las doce filas P0/P1 sin tarea ni bloqueo (ítems 634 y 660)

`PRE19-R §6` contó once filas P0/P1 fuera de la tabla anterior. **La cuenta se
comprueba: son once**, tres P0 y ocho P1, y ninguna aparece en las veinticuatro
filas de §8. Nueve llevan sólo una etiqueta de campaña `C-xx` o la frase «oráculo
documentado», que no dice qué se hace ni cuándo; las otras dos llevan un
identificador que existe en otro documento pero que no estaba trazado aquí
(`T-C14-14` en `PRE19-E.md:75`, y `R43`, que no tenía nada escrito). El 660 sumó
`R15` —P1 que `PRE19-R §6` no contó y que tampoco figuraba en §8—, así que la
tabla de abajo tiene **doce** filas: tres P0 y nueve P1; de `R15` lo bloqueado por
`D-6` (D-03) es la trayectoria (`C-08b`), no el valor del equilibrio (`C-08a`),
que se calcula en `ThermalModel.Equilibrium` (`ThermalModel.cs:313-368`).

La causa es de forma y se corrige aquí: `plan/TAREAS.json` tiene **29 IDs y ninguno
es `C-xx`**, así que una campaña no es una tarea. La columna «destino» nombra por eso
**la unidad del ciclo que la ejecuta** además de la campaña. No se crea ningún
identificador del catálogo: se usan `C19-B` y `C21-B`, que son tareas del paquete, y
dos **etiquetas internas de este inventario** —`T-C14-14` y `T-N10`— para unidades que
el paquete no nombra (§4.5); el catálogo no se toca. Si una medición falla, la unidad
de reparación la abre el padre antes de `C19-R`/`C21-R`; es el único punto que esta
sección deja condicionado, y es a propósito: **un P0 no se cierra con una etiqueta de
campaña, se cierra con el rojo observado**.

| fila | clase | prio | destino (tipo · unidad · ciclo) | oráculo y tolerancia | evidencia esperada |
|---|---|---|---|---|---|
| `R02` | cobertura | P1 | **tarea** · `C19-B`, campaña `C-05` · C19 | residuo de Kepler `M − (E − e·sin E)` con `M = n(t−t₀)` calculado fuera del propagador, sobre elípticas e hiperbólicas **del catálogo de 40 cuerpos** (hoy sólo dominio sintético). `1e-11` rad (`PropertyOrbitTests.cs:87`; la cota declarada es 2,3e-12) | `dotnet test <repo>-worktrees\<unidad>\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~PropertyOrbit"`; la prueba recorre `DefaultSolarSystem.Create` y falla si un cuerpo supera `1e-11`; mutar el signo de `e·sin E` debe ponerla en rojo |
| `R03` | cobertura | P1 | **tarea** · `C19-B`, campaña `C-04` · C19 | `h = √(μ·p)` evaluado en la prueba sobre el catálogo completo (hoy sólo el dominio sintético de la Tierra). `1e-12` relativa (`PropertyOrbitTests.cs:100`) | misma corrida que `R02` con la variante de rieles; el control negativo es mutar `ConicOrbit.p` o el semieje y exigir el rojo |
| `R04` | cobertura | P1 | **tarea** · `C19-B`, campaña `C-03` · C19 | `v² = μ_p(2/r − 1/a)` y `T = 2π√(a³/μ_p)` sobre `CelestialBody.Orbit` de los 40 cuerpos; `1e-12` relativa, el patrón de `PropertyGravityTests.cs:22` | prueba nueva en `PropertyOrbitTests`/`PropertyGravityTests` que itera el catálogo; mutar `DefaultSolarSystem` en un semieje debe ponerla en rojo |
| `R05` | cobertura | P1 | **tarea** · `C19-B`, campaña `C-09` · C19 | `ρ(h)` de forma cerrada y **`F` nula en `h = H`** por continuidad del arrastre, que hoy no se mide: el borde sólo se prueba sobre la densidad. `1e-12` relativa y borde exacto (`PropertyAtmosphereTests.cs:28`) | `dotnet test …csproj --filter "FullyQualifiedName~PropertyAero"` y la misma corrida con `--filter "FullyQualifiedName~PropertyAtmosphere"`; mutar el corte `h > H` de `DragModel` debe poner en rojo |
| `R07` | cobertura | **P0** | **tarea** · `C19-B`, campaña `C-12` (prueba nueva) · C19; si diverge, unidad de reparación sobre `FlightSimulator.cs:1236-1249` antes de `C19-R`. Cierra también `R41`: una sola tarea | `I = m(w²+h²)/12` **de una placa suelta por las dos rutas** (`Vessel.cs:613` y `FlightSimulator.cs:1247`); `1e-15` relativa, que es una multiplicación y una división. Las dos rutas son públicas: una nave de una sola placa da `Vessel.Inertia` y la misma placa desprendida da `simulator.Debris[0].Body.Inertia` (`FlightSimulator.cs:162,1215`) | `dotnet test …csproj --filter "FullyQualifiedName~PropertyInertia"`; **qué prueba**: que las dos copias dan el mismo número hoy. Control negativo: cambiar el piso `1e-6` de una sola copia (`Vessel.cs:625` contra `FlightSimulator.cs:1248`) debe separarlas y poner la prueba en rojo; si sobrevive, la fila pasa a defecto y no hay oráculo para la copia de `FlightSimulator` |
| `R08` | cobertura | P1 | **tarea** · `C19-B`, campaña `C-07` para la escala y **la mitad de consumo que hoy no existe** · C19 | dos oráculos: `a = F/m` desde la definición (225 tf sobre 10 t → 220,5 m/s²), `1e-9` relativa; y `ṁ = F/Isp` en t/s, identidad física de la definición de ISP evaluada en la prueba (no la constante de `PartDefinition.cs:166`), `1e-12`. La cifra escrita a mano de `Editor.cs:1517` deja de ser la fuente | `dotnet test …csproj --filter "FullyQualifiedName~PropertyIntegrator"` para la escala y una propiedad nueva de consumo en `Vessel` para el flujo; **qué prueba**: que el empuje escala con `F/m` y el consumo con `F/Isp`. Es la única forma de que el oráculo distinga `MaxMassFlow` y `EffectiveIsp`, que hoy el Δv no distingue (`PRE19-F.md:70-77`): mutar cualquiera de los dos debe poner en rojo |
| `R12` | cobertura | **P0** | **tarea** · `C19-B`: **no falta oráculo, falta el control negativo** · C19 | identidad de un paso, `v' = v + a·dt` y `r' = r + v·dt + a·dt²`, distinguible del explícito por `a·dt²`; `1e-12` relativa (`PropertyIntegratorTests.cs:90`) | `--filter "FullyQualifiedName~PropertyIntegrator"`; **qué prueba**: que el oráculo tiene diente. Se muta el orden del integrador a explícito y la prueba **debe** caer; si sigue verde, `R12` es defecto y C19 no tiene oráculo para el orden |
| `R13` | mutación | **P0** | **tarea** · `C19-B`: mutación de `MaxPhysicsStep` (`FlightSimulator.cs:82`, 0,05 s) y de la tabla de rieles · C19 | paso observado `= min(restante, 0,05)`; lo leen la identidad de un paso (`1e-12`) y el cociente de derivas `≥ 100` (`PropertyIntegratorTests.cs:54`) | `--filter "FullyQualifiedName~PropertyIntegrator"`; **qué prueba**: que el paso es observable y que sus dos lectores reaccionan. Mutar 0,05 → 0,1 y la tabla de `TimeWarpController` debe cambiar el paso medido o poner en rojo; si nada se mueve, el paso no está atado a ninguna prueba |
| `R14` | cobertura | P1 | **tarea** · `C19-B`: control negativo del oráculo de arrastre · C19 | `F(2v)/F(v) = 4`, ortogonalidad y terminal `5,6 m/s`; `1e-12` relativa (`PropertyAeroTests.cs:86-111`, `:180-183`). Ojo: el cociente y la ortogonalidad **son invariantes** al coeficiente, así que el diente tiene que salir por el terminal | `--filter "FullyQualifiedName~PropertyAero"`; mutar `DragConstant` 1,5 → 3,0 (`DragModel.cs:33`) y exigir el rojo del terminal; un verde deja el oráculo sin diente sobre el valor |
| `R15` | cobertura | P1 | **tarea** · `C19-B`, campaña `C-08a` · C19; el **valor** (`C-08a`) no depende de ninguna decisión; la **trayectoria** (`C-08b`) queda bloqueada por `D-6` (D-03, sin decidir) | el valor de `T = v^1.85·ρ^{1/2.2}/1.47 − 100`, luego techo y suavizado, evaluado en la prueba y **no sólo la pendiente**; `1e-12` relativa en la región pura, `T ∈ [1, 1000]` (`PRE19-F.md:221`). Hoy la familia mide una regresión log-log sobre la pendiente (`PropertyThermalTests.cs:21-26`). `ThermalModel.Equilibrium` (`ThermalModel.cs:313-368`) no usa `CoolingTau`, que sólo entra en `Approach` (`ThermalModel.cs:422`), así que el valor es medible sin `D-6` | `dotnet test …csproj --filter "FullyQualifiedName~PropertyThermal"`; **qué prueba**: que el valor de `T` en la región pura coincide a `1e-12`. Mutar `VelocityExponent` 1,85 (`ThermalModel.cs:40`) debe ponerla en rojo; el valor queda `NO_MEDIDO` porque `C-08a` está especificada y sin archivo (`C19-CAMPANAS.md:252`, `:1453`), no por `D-6` |
| `R21` | cobertura | P1 | **unidad** · `T-C14-14` · C21 (etiqueta interna de este inventario, §4.5). Se registra aquí porque existía en `PRE19-E.md:75` y no figuraba en §8: la traza se rompía entre dos documentos | round-trip de una flota de **N** naves con el **orden verificado por índice**, no por conjunto (hoy `FleetSaveTests` guarda y relee dos, `FleetSaveTests.cs:44-56`). N se declara antes de la corrida; `src/Ors.Core` no impone tope (0 coincidencias de `MaxFleet`/`MaxVessels`/`FleetLimit`) | `--filter "FullyQualifiedName~FleetSave"`; la prueba construye N naves con cuerpo central distinto por índice y compara nave por nave después de releer; invertir el orden en el escritor debe ponerla en rojo |
| `R43` | cobertura | P1 | **unidad** · `T-N10` (etiqueta interna de este inventario, §4.5), **la misma que `N-09`**: es el mismo código (`GameSettingsStore.cs:64`) y el duplicado no estaba declarado hasta `PRE19-R §5`. Una sola unidad cierra las dos | `UnauthorizedAccessException` no sale de `GameFlow.Settings` (`GameFlow.cs:169`) durante el arranque; la prueba de acceso denegado que no tumba el arranque (`PRE19-P.md:315`) | `--filter "FullyQualifiedName~GameSettings"`; **qué prueba**: que `Load` con acceso denegado devuelve la fábrica en vez de propagar. Se maneja la excepción y el arranque sigue |

**Nota de la corrección (ítem 684): el valor de `R15` no está bloqueado por
`D-6`.** Es la lectura anterior a la partición `C-08a`/`C-08b`
(`C19-CAMPANAS.md:252-253`). `ThermalModel.Equilibrium` (`ThermalModel.cs:313-368`)
calcula el valor y no usa `CoolingTau`, que sólo entra en `ThermalModel.Approach`
(`ThermalModel.cs:422`); la tarjeta lo dice en `C19-CAMPANAS.md:696-708`. `D-6`
(D-03) bloquea la **trayectoria** (`C-08b`), no el **valor** (`C-08a`). La fila
`R15` de `pre19-matriz.csv:16` y la fila `D-6` de
`DECISIONES-PENDIENTES.md:186` quedan corregidas con esta misma lectura.

**Regla de los tres P0.** Ninguno de los tres se cierra con una etiqueta: `R07`
prueba que las dos copias de inercia coinciden a `1e-15`; `R12` prueba que la
identidad de un paso distingue el orden semi-implícito del explícito a `1e-12`;
`R13` prueba que el paso de 0,05 s es observable y que sus dos lectores reaccionan
a una mutación. En los tres casos la evidencia es una corrida con su control
negativo observado y pegada, no el nombre de la campaña. `R07` y `R12` no tienen
tolerancia que ajustar: la de `R07` sale de una multiplicación y una división
(`1e-15`) y la de `R12` del término `a·dt²` que separa las dos formulaciones.

**Convención del CSV.** El destino se registra en la columna
`estado_consolidado` con el prefijo `destino:`, después del estado que ya había.
No se agrega ninguna columna: el archivo sigue con ocho y con 58 filas.

**Deduplicación de estas doce.** `R07` y `R41` comparten `C-12` y una sola tarea;
`R43` y `N-09` comparten `T-N10`. El reparto queda en **tres unidades para doce
filas**: `C19-B` ejecuta diez —siete con campaña nombrada (`C-03`, `C-04`, `C-05`,
`C-07`, `C-08`, `C-09`, `C-12`) y tres como control negativo de un oráculo que ya
existe—, `T-C14-14` ejecuta una y `T-N10` ejecuta una; las dos últimas son etiquetas
internas de este inventario y no filas del catálogo (§4.5). Ninguna fila queda sin
unidad y ninguna unidad queda sin la fila que la pide. Los cinco pares que declara
§1 (`R07`/`R41`, `R37`/`N-02`, `R17`/`N-06`, `R43`/`N-09` y `R18`/`R25`) no cambian
esta cuenta de filas: las doce de esta tabla son doce identificadores distintos y
ninguna se repite dentro de ella.

---

## 9. Contradicciones entre inventarios y qué prevalece

Se citan porque el encargo lo pide y porque cada una cambia una cifra que se usa
para decidir.

1. **Cuántas banderas hay.** `PRE19-E.md:112` cuenta «29 únicas / 30
   coincidencias»; `PRE19-J.md:163-166` cuenta 28 de escena más `--perfil` y
   explica el «29 coincidencias / 28 únicas». Medido aquí sobre `game/Scripts`:
   **29 identificadores únicos**, de los cuales `--perfil` no es bandera de escena
   (`SelfTest.World.cs:629`). **Prevalece 28 banderas de escena**, porque la
   fuente única es `verify.ps1:233-281` y su `-ListarEscenas` (`:286`); las
   dos cifras describen el mismo árbol con denominadores distintos. Re-medido en
   `c2d2de0`: **29 identificadores únicos** y **28 banderas de escena** (21 en
   `$autotests`, 1 en `$perfiles` y 6 en `$escenasExplicitas`).
2. **`--screens-test` «fuera de la puerta».** `TODO.md:751` dice «fuera de la
   puerta». Verificado: **no existe la bandera** `--screens-test`
   (`grep` sobre `game/Scripts`: 0 coincidencias en `SelfTest.Screens.cs`); la
   prueba corre dentro de `--menu-test` (`Menu.cs:163,243,248`), que **sí** está
   en la puerta (`verify.ps1:235`). «Fuera de la puerta» significa fuera de la
   **puerta de escritura** `PlayerFile`, y eso es cierto
   (`SelfTest.Screens.cs:40-42`, `File.WriteAllText` en `:146`).
   **Prevalece el código:** el problema es real y peor de lo que sugiere la
   frase, porque el test que escribe archivos reales corre en cada verde de la
   puerta.
3. **Líneas de `game/`.** `PRE19-P.md:250` y `PRE19-J.md:329-335` coinciden en
   27 064 no vacías; la matriz publica 26 179. Re-medido en `81a5e9c`: 37
   archivos, 31 196 totales, **27 064 no vacías**, 13 959 en `SelfTest.*` y
   **13 105** de producción. Re-medido en `c2d2de0`: **31 618 totales**, **27 432
   no vacías**, **14 255** en `SelfTest.*` y **13 177** de producción.
   **Prevalece 27 432 / 13 177** para el candidato, y 27 064 / 13 105 para el SHA
   inventariado.
4. **Cuántos lectores de versión.** El CSV dice nueve; `PRE19-P.md:36` mide once.
   **Prevalece once**, con la tabla línea por línea.
5. **615: ¿resolución o excepción?** `REGLAS.md:5` admite excepción expresa para
   P2/P3; `ACEPTACION.md:22` dice «615 exige resolución, no excepción».
   **Prevalece `ACEPTACION.md:22`**: es la sección V3.2, es específica para ese
   ID y es posterior a la regla general. En `c2d2de0` la resolución ya está
   escrita: `817072c` hizo que la familia declare `NO_MEDIDO` en headless
   (`SelfTest.Hud.cs:3448-3499`).
6. **R17: ¿constante o construcción?** El CSV afirma que la restitución es «una
   constante declarada»; `PRE19-F.md:181-187` muestra que no hay constante en
   producción. **Prevalece el código** (`VesselCollision.cs:130-139`).
7. **R18: qué líneas esquivan el lector.** El CSV y `PRE19-E.md:73` citan
   `EvaRules.cs:483` y `FlightSimulator.cs:1038`. Verificado: `:1038` es
   `if (!CanRoll)` y la gravedad de rodadura pasa por
   `ContactGravityMagnitudeAt` (`:1057`), que por diseño no aplica `NoGravity`
   (`:432-436`). **Prevalece el código:** el único bypass es `EvaRules.cs:483`.
8. **R36 cifras.** El CSV dice 49 filas no atribuidas y 41 huecos cerrados por
   prosa; `PRE19-E.md:108-109` mide 797 filas, 0 huecos abiertos, 13 no resueltas
   y 36 sin prueba concreta. **Prevalece la medición del script**, que es lo que
   `REGLAS.md:8` exige como fuente.
9. **Costo de la puerta.** `CONTRATO-HANDOFF.md:77` (26,5 s, 29/11/2026) contra
   `PRE19-M.md:170-184` (build 10,43 s + suite 3,87–6,24 s, 1174 casos en su
   SHA, 01/12/2026). **Prevalece la medición más reciente**, por fecha, por
   recuento y porque declara la carga de la máquina; el recuento de hoy es 1187
   casos y 157 suites (§3.3), y los tiempos no se re-midieron.
10. **R09 divergencias.**
    111 filas; el catálogo de hoy coincide en las doce. **Prevalece el catálogo**,
    verificado fila por fila en §5.3.

---

## 10. Las dos áreas sin estado (ítem 633)

`INVENTARIO.md:4-15` fija diez áreas con evidencia obligatoria. Ocho tenían
estado medido en los seis documentos; `PRE19-R §8.2` comprobó que **`Git` y
`Motor` no tenían ninguno**, y son justo las que gobiernan la puerta. Se miden
aquí, en `c2d2de0`, con los comandos que pide `INVENTARIO.md:17`.

### 10.1 Área `Git` — `INVENTARIO.md:6`: raíz, SHA, rama, estado, worktrees, submódulos y LFS

| qué pide | medido | comando |
|---|---|---|
| raíz | worktree `<repo>-worktrees/ors-pre19-fix`; el repositorio común está en `<repo>` y el `.git` de esta copia en `<repo>/.git/worktrees/ors-pre19-fix` | `git rev-parse --show-toplevel`; `git rev-parse --git-common-dir`; `git rev-parse --git-dir` |
| SHA | `c2d2de029fe16f15cb7762f012772e779d443362`, corto `c2d2de0` | `git rev-parse HEAD` |
| rama | `feat/pre19-fix`; `master` está en el **mismo SHA** | `git branch --show-current`; `git worktree list --porcelain` |
| estado | **limpio**: `git status --short` sin líneas; **617** archivos versionados | `git status --short`; `git ls-files` |
| worktrees | **2**: `<repo>` (`master`, `c2d2de0`) y `ors-pre19-fix` (`feat/pre19-fix`, `c2d2de0`) | `git worktree list --porcelain` |
| submódulos | **ninguno**: no hay `.gitmodules` | `Test-Path.gitmodules` → `False` |
| LFS | **no se usa**: no hay `.gitattributes` y `git lfs ls-files` devuelve vacío | `Test-Path.gitattributes` → `False` |
| remoto | `origin` es `https://github.com/asenbanskaliev/ORBITAL.git`, pero **no existe ninguna referencia remota** (`git branch -r` vacío; `git rev-parse origin/master` → `fatal: Needed a single revision`): en esta copia nunca se hizo `fetch`, así que **no se puede afirmar que el remoto tenga este SHA**. Ocho ramas locales, ninguna con upstream | ídem |

Qué se versiona y qué no, que es la mitad útil del área:

| se versiona | no se versiona | por qué |
|---|---|---|
| `analisis/` (281 archivos), `tests/` (158), `src/` (110), `game/` (43), `tools/` (6) y los documentos de la raíz | `bin/`, `obj/`, `.godot/`, `export/` | son salidas de compilación y de exportación: `.gitignore:2,3,9,11`; `git check-ignore -v` lo confirma |
| el código, las pruebas y los informes | `analisis/ejecuciones/` | es el registro por corrida de 622: cientos de líneas de salida por corrida y por máquina, y se conserva en disco para diagnosticar un rojo (`.gitignore:35`) |
| — | `agentes.txt`, `opencode.json` | archivos personales del mantenedor (`.gitignore:39-40`) |

Dos observaciones que el área deja a la vista: **la evidencia por corrida que
`REGLAS.md:8` exige no está en el repositorio** —vive en disco, excluida a
propósito, así que cada informe tiene que adjuntarla o nombrarla por carpeta—, y
el árbol versiona un binario ajeno al producto
(`ORBITAL_AUDITORIA_OPENCODE_V2.zip`) que ningún ciclo usa.

Consecuencia para la puerta: el SHA que C19-C24 tienen que registrar es el de
este worktree, y hoy coincide con `master`; si se integra otra rama, el SHA de
`master` cambia y `C24.md:12` obliga a reabrir C24 y las puertas afectadas.

Dos datos de esa foto se mueven con cada unidad en vuelo y no se re-miden acá:
**los worktrees** (`git worktree list --porcelain` devolvía 2 en `c2d2de0`, 6 en
`PRE19-R2.md:66` y otro número en cualquier momento) y **el SHA de `master`**.
El SHA que la puerta registra es el `sha_destino` del encabezado, no el de esta
tabla; la tabla dice qué se midió y en qué árbol.

### 10.2 Área `Motor` — `INVENTARIO.md:8`: ejecutable, edición.NET, versión, `project.godot`, renderer, presets y plantillas

| qué pide | medido | comando o archivo |
|---|---|---|
| ejecutable | `%LOCALAPPDATA%\Programs\Godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe` | ruta instalada por usuario |
| versión | **`4.7.2.stable.mono.official.ed1daf0bf`**, leída del binario y no de la ruta | `…_console.exe --version` |
| edición.NET | sí: `Godot.NET.Sdk/4.7.2`, `net8.0`; `project.godot` declara `C#` entre sus features | `game/Ors.Game.csproj:1-4`; `project.godot:17` |
| `project.godot` | `config_version=5`, escena principal `res://Scenes/Menu.tscn`, 1280×720, `canvas_items` | `project.godot:10,16,22-24` |
| **renderer** | **`gl_compatibility`** | `project.godot:32` — `renderer/rendering_method="gl_compatibility"` |
| presets | **no hay**: `0` archivos `export_presets.cfg` en el árbol | `Get-ChildItem -Recurse -Filter export_presets.cfg` → `0` |
| **plantillas de exportación** | **no hay ninguna**: `%APPDATA%\Godot\export_templates` existe y está **vacío** (`0` elementos, contando recursivo) | `Get-ChildItem "$env:APPDATA\Godot\export_templates" -Force -Recurse` → `0` |
| plantillas de escena | **cuatro** `.tscn` y ninguna adicional: `Menu`, `Main`, `Hub`, `Editor`; el resto del árbol se construye por código (`project.godot:6-8`) | `Get-ChildItem game -Recurse -Filter *.tscn` → `4` |
| banderas de exportación | `--export-release <preset> <path>` existe y **exige un preset declarado en `export_presets.cfg`** | `…_console.exe --help` |

**Contradicción medida dentro de `project.godot`:** `:17` declara
`config/features=PackedStringArray("4.7", "C#", "Forward Plus")` y `:32` declara
`gl_compatibility`. Godot guarda en `config/features` el renderer con el que se
creó el proyecto, así que una lista que dice `Forward Plus` y un método que dice
`gl_compatibility` no describen el mismo motor: o el proyecto se guardó como
Forward+ y el método se editó a mano, o al revés. **No se corrige aquí** —cambiar
el renderer mueve C20 y C23 enteros, y exige decisión del propietario—, pero queda
declarado, que es lo que `C20.md:6` pide («Registrar … renderer»), y desde el 643
tiene **fila propia como decisión** (`D-12`) y no sólo el ítem `641` de `TODO.md`.

**Lo que cada ciclo exige de esta área y qué hay hoy:**

| ciclo | qué exige | estado medido |
|---|---|---|
| C20 | registrar el renderer entre las condiciones de la medición (`C20.md:6`) | **cumplido por esta sección**: el proyecto declara `gl_compatibility`, el backend de compatibilidad y no Vulkan, sobre la Iris Xe integrada (`PRE19-M.md:27-29`); cualquier expectativa de GPU de C20 y C23 se mide contra OpenGL, y el `Forward Plus` de `:17` no describe el método declarado en `:32` |
| C24 | «preset real» y «templates de la misma versión Godot.NET» (`C24.md:6`) | **no cumplido y bloqueante**: no hay preset (`N-05`) **ni plantillas** —la carpeta está vacía—, así que `--export-release` no tiene con qué armar el binario. `C24-A` sigue bloqueado por `T-N06` |
| C24 | confirmar las banderas con la ayuda de la versión (`C24.md:6`) | **cumplido**: `--export-release <preset> <path>` y `--headless` figuran en `--help` de 4.7.2 |
| C23 | 0 errores del motor en los escenarios calificantes (`C23.md:19`) | **pendiente y con precondición**: las escenas con ventana exigen el ensamblado, y hoy `game/.godot/mono/temp/bin/Debug/Ors.Game.dll` **no existe**: sin `dotnet build Ors.slnx` la escena queda viva para siempre (`CONTRATO-HANDOFF.md:82-89`) |

### 10.3 SHA de C18 — `85d5ae0` aceptado contra `b175fbb` de cierre (ítem 643)

`ACEPTACION.md:15` pide declarar el **SHA de C18**, y el inventario no lo tenía.
`PRE19-E.md:46` trae el dato con una discrepancia que no estaba resuelta en
ningún lado: la cuarta aceptación auditó `85d5ae0` y el cierre de la fase se cita
sobre `b175fbb` (`COLA-UNIDADES.md:435`). Los dos commits existen y el segundo
desciende del primero; esto es lo que hay entre ellos, medido en este árbol:

| medición | valor | comando |
|---|---|---|
| objeto y SHA completo del aceptado | `commit`, `85d5ae0f327eca9ba8cbc13a23ed029a7be50002` | `git cat-file -t 85d5ae0`; `git rev-parse 85d5ae0` |
| objeto y SHA completo del cierre citado | `commit`, `b175fbb9f467765cb03f49f7667ce9f6835de44a` | ídem `b175fbb` |
| linaje | `85d5ae0` es ancestro de `b175fbb` | `git merge-base --is-ancestor 85d5ae0 b175fbb` → código `0` |
| commits entre los dos | **6** | `git rev-list --count 85d5ae0..b175fbb` → `6` |
| qué tocan esos seis | `b175fbb` cierra el 614 y abre el 615, `2b9c7fb` integra la rama, `ca71127` aprueba C18-quater, `db0824f` cierra el 613, `4a6cfa7` integra, `609e15c` documenta las familias del HUD | `git log --oneline 85d5ae0..b175fbb` |
| archivos | líneas cambiadas: `ESTADO.md` (2), `PRUEBAS.md` (35), `TODO.md` (5), `analisis/C18QUATER-VALIDACION.md` (nuevo, +465) y `analisis/cambios/612-franja-nave.md` (+7); en total **498 inserciones y 16 borrados** | `git diff --stat 85d5ae0..b175fbb` |
| líneas de producto | **0** | `git diff --stat 85d5ae0..b175fbb -- src game tests tools` sin líneas |

**Resolución.** Se declaran las dos piezas por separado, que es lo que faltaba:

- **`sha_c18 = 85d5ae0f327eca9ba8cbc13a23ed029a7be50002`**: es el árbol sobre el
  que la cuarta aceptación midió y aprobó (`C18QUATER-VALIDACION.md:8`).
- **`sha_cierre_c18 = b175fbb9f467765cb03f49f7667ce9f6835de44a`**: es el commit
  en que `COLA-UNIDADES.md:435` sostiene el cierre de fase. **No tiene aceptación
  propia y no se le atribuye una**: es la foto de cierre, no un segundo PASS.

Los seis commits que los separan son documentación —incluido el propio informe de
la cuarta aceptación— y **ninguna línea de `src/`, `game/`, `tests/` ni
`tools/`**, así que el contenido de producto aceptado en `85d5ae0` es el que hay
en `b175fbb` y `sin_impacto: true` está medido, no supuesto. **No se abre tarea ni
fila de matriz:** no hay deuda que reparar, el defecto era la declaración ausente y
queda hecha. Si el propietario quiere que `b175fbb` tenga aceptación propia, es
una decisión suya y no una medición pendiente.

## Key Learnings

- **La deuda del proyecto ya no está en el código: está en las fotos.** Cinco
  filas cambian su cifra o su estado con una lectura del árbol (R09, R18, R32,
  R36, R41) y ninguna exige código nuevo; lo que sigue abierto son cuatro
  decisiones de producto y doce filas nuevas.
- **R09 dejó de ser una decisión y ya no ocupa el lugar de una.** El catálogo
  coincide 12 de 12, el documento se corrigió en 625 y 627, y lo único que queda
  en la tabla del propietario es una elección menor y explícita (`D-3`: qué
  variante de las cuatro piezas con variantes se fija) más la guarda `T-N12`.
- **La puerta de C21 no se puede abrir antes de cerrar 623.** El único test que
  escribe los archivos reales del jugador corre dentro de `--menu-test`, es decir
  en cada verde de la puerta, y restituye con `File.WriteAllText`: provocar
  fallos de escritura sobre ese estado no aísla nada.
