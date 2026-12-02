# C00-A · Registro de herramientas de auditoría

Qué mecanismos de auditoría **ya existen**, qué mide cada uno, dónde está su
límite y cómo se amplía sin duplicarlo. El plan pide «reutilizar lo existente;
justificar cualquier nueva dependencia y pedir autorización cuando corresponda»
(`planes/INVENTARIO.md:10`).

Regla de lectura de este documento: **si un mecanismo ya mide algo, la tarea
nueva lo extiende; no crea un segundo dueño de la misma cifra.**

---

## 1. Resumen

| # | mecanismo | ruta | qué mide | estado hoy | costo |
| ---: | --- | --- | --- | --- | --- |
| 1 | Mutación manual por informe | `analisis/PRUEBAS-DIENTES*.md` (63 archivos) | si una prueba concreta cae ante una mutación concreta | 672 filas sobre 397 de 1 080 pruebas | alto por fila (editar, `Rebuild`, correr) |
| 2 | Índice y recuento de mutación | `tools/cobertura-mutacion.ps1` (1 192 líneas) | cruza los 63 informes contra `--list-tests` | 129/129 suites, 36,8 % de pruebas, 0 huecos abiertos | 9,4 s medidos |
| 3 | Verificación completa | `tools/verify.ps1` (880 líneas) | build + suite + 27 autotests de escena, con tope y detección de `ERROR:` | verde del núcleo medido hoy | 26,5 s con escenas |
| 4 | Cierre de tanda | `tools/cerrar.ps1` (363 líneas) | build + suite + recuento de cifras + índice de auditorías | existe | ~30 s |
| 5 | Autotests de escena | `game/Scripts/SelfTest*.cs` (15 archivos, 13 363 líneas; medido el 1/12/2026, ítem 586) | la capa Godot de punta a punta, sin ventana | 27 banderas | requiere Godot 4.7.2 mono |
| 6 | Pruebas de propiedades | `OrbitalPropertyTests`, `FlightPropertyTests` | invariantes sobre un dominio generado con semilla literal | 2 suites, 4 propiedades | ms |
| 7 | Guardas de texto | `TextosConUnSoloDuenoTests`, `LocalizationTests` | un solo dueño por texto; ninguna clave falta | 3 + 17 casos | ms |
| 8 | Auditoría de huérfanos | `analisis/HUERFANOS.md`, `HUERFANOS-REGLAS.md` | miembros sin llamador y reglas sin consumidor | foto manual, congelada | manual |
| 9 | Auditoría de comentarios | `analisis/AUDITORIA-COMENTARIOS.md` | comentarios que describen código que ya cambió | foto manual | manual |
| 10 | Procedencia | `analisis/PROCEDENCIA.md` (59 KB) | de dónde sale cada cifra tomada dla referencia medida | foto manual | manual |
| 11 | Evidencias vigentes | `analisis/EVIDENCIAS-VIGENTES.md` | qué evidencia sigue válida y cuál venció | foto manual | manual |
| 12 | Cobertura de piezas | `analisis/COBERTURA-PIEZAS.md` (42 KB) | pieza por pieza contra la tabla de referencia | foto manual | manual |
| 13 | Aplicador de fragmentos | `tools/aplicar-cambios.ps1` (155 líneas) | aplica `analisis/cambios/*.md` en una pasada | existe, 105 fragmentos | ~1 s |
| 14 | Integración de unidad | `tools/integrar.ps1` (137 líneas) | commit con rutas explícitas, merge, limpieza | existe | ~5 s |
| 15 | Preparación de unidad | `tools/nueva-unidad.ps1` (81 líneas) | worktree + rama + índice CodeGraph | existe | ~10 s |

---

## 2. El mecanismo central: mutación manual con informe

### 2.1 Cómo funciona

Cada unidad de auditoría aplica **una edición de una línea** en `src/`, compila
con `-t:Rebuild`, corre la suite filtrada, observa si la prueba cae, restaura el
archivo por copia byte a byte y compara el SHA-256. El método está escrito en
cada informe; el más explícito es `analisis/PRUEBAS-DIENTES-TECLAS-COLOR.md:9-17`:

> (1) una edición de una línea en `src/`; (2) `dotnet build … -t:Rebuild` y
> `dotnet test --no-build --filter "FullyQualifiedName~<suite>"` (el `-t:Rebuild`
> es obligatorio: `Copy-Item` devuelve la fecha vieja al archivo restaurado y
> MSBuild saltea la compilación); (3) restauración por copia byte a byte y
> comparación de SHA-256 contra el archivo leído antes de mutar.

Cada fila de la tabla de un informe responde cuatro preguntas: qué rama del
núcleo se mutó, con qué edición, qué línea de aserción falló y con qué salida.

### 2.2 Qué hay

| cifra | valor | fuente |
| --- | ---: | --- |
| informes | 63 | `analisis/PRUEBAS-DIENTES*.md` |
| filas de auditoría | 672 | `cobertura-mutacion.ps1` |
| pruebas con mutante observado | 397 de 1 080 (36,8 %) | ídem |
| suites con al menos una fila | 129 de 129 | ídem |
| veredicto «muerde» | 631 | `AUDITORIAS-POR-MUTACION.md:138-143` |
| veredicto «diente corto» | 8 | ídem |
| veredicto «no muerde» | 23 | ídem |
| sin clasificar | 10 | ídem |
| huecos declarados | 41, **0 abiertos** | ídem |
| filas no atribuidas por el script | 49 (7,3 %) | ídem |

### 2.3 Límite

- **Cuesta caro por fila.** Una edición, un `Rebuild` y una corrida por mutación.
  Por eso el proyecto auditó 397 pruebas en doce ciclos y no 1 080.
- **La fila es una foto.** Vale para la prueba que se auditó, en el árbol de ese
  día. `KeyBindingsTests` pasó de 23 a 57 pruebas después de su auditoría y la
  suite sigue contando como auditada (`inventario.md` §9.3).
- **El veredicto es texto libre clasificado por léxico.** `Get-VerdictKind`
  (`cobertura-mutacion.ps1:27-31`) decide con palabras; una fila redactada de
  otra forma cae en «sin clasificar».
- **49 filas no se atribuyen**, casi siempre porque un `|` crudo parte la celda.

### 2.4 Cómo se amplía sin duplicar

1. Escribir filas nuevas en un informe **nuevo** de `analisis/PRUEBAS-DIENTES-*.md`
   con la cabecera que el script ya reconoce. No hace falta tocar el script.
2. Para las 29 llamadas que leen `MaxPhysicsStep` (`inventario.md` §9.2) **no**
   hacen falta 29 mutaciones: una prueba que fije el paso como literal y una
   mutación que la ponga en rojo cubren el criterio. Es el patrón de
   `FlightPropertyTests.cs:52-63`.
3. Si se quiere automatizar, la decisión es de C16 y es una **dependencia
   nueva** (Stryker.NET). El plan exige justificarla, medir el costo y pedir
   autorización; hasta entonces el camino barato es el punto 2 de §2.4 de
   `inventario.md`: que el script diga **qué pruebas faltan por suite**.

---

## 3. El índice: `tools/cobertura-mutacion.ps1`

### 3.1 Qué hace

Lee los 63 informes, extrae la suite y la prueba mutada de cada tabla
(tolerando dos formatos), las cruza contra `--list-tests` agrupado por el cuarto
segmento del nombre completo, y publica:

- suites con auditoría / total;
- pruebas auditadas / total;
- suites sin auditar, en orden alfabético;
- las filas y tablas que no pudo resolver, con archivo y línea;
- la lista de huecos declarados, partida en **abiertos** y **cerrados después**,
  con el criterio de `Get-CierreFila` (`:37-42`).

Sin `-Actualizar` **no escribe nada** (`:16`). Con `-Actualizar` reescribe sólo
tres bloques del índice, entre marcadores (`:44-51`).

### 3.2 Límite

- **Publica dos cifras que se leen como una.** «129 / 129» al lado de «36,8 %»
  invita a creer que la cobertura es total. El nombre del script dice
  «cobertura» y lo que mide es *amplitud* más un recuento de pruebas.
- **No dice qué falta.** Imprime el total de pruebas sin auditar (683) y las
  suites sin ninguna fila (0), pero no la lista de pruebas pendientes por suite.
- **No detecta que una suite creció.** La prueba nueva simplemente no aparece
  en ninguna fila; el total de 1 080 sí lo refleja, el juicio sobre la suite no.

### 3.3 Cómo se amplía sin duplicar

Extender la salida, no el criterio: una sección «pruebas sin fila, por suite»,
ordenada por el riesgo de la matriz. Es un cambio de presentación sobre datos que
el script ya tiene resueltos. Tarea T-C16-03.

---

## 4. `tools/verify.ps1`

### 4.1 Qué hace

Build → `dotnet test` → 27 autotests de escena con tope de 120 s cada uno
(`:103`). Decide por código de salida **y** por texto: una escena que registra
una línea `ERROR:` es un fallo aunque salga con 0 (`:18-24`, `:118`); una fuga de
recursos también. Sin Godot **sale con 1 y enumera las escenas que no corrió**:
un verde sin escenas no se informa como verde completo.

Modos: `-SoloNucleo`, `-SinEscenas` (salteo declarado), `-ListarEscenas` (no
compila ni abre nada), `-Perfil` (el presupuesto de tiempos decide), `-RutaGodot`.

### 4.2 Límite

- **No tiene prueba propia.** Su veredicto sostiene todos los cierres del
  proyecto y no hay un caso que demuestre que devuelve 1 cuando debe.
- **Los 120 s por escena son un tope de reloj**, no una medición: una máquina
  lenta puede convertir un verde en rojo.
- **`-SinEscenas` devuelve 0** y el mensaje lo aclara, pero el código de salida
  no distingue «verde del núcleo» de «verde completo». Quien mire sólo
  `$LASTEXITCODE` no lo ve.

### 4.3 Cómo se amplía sin duplicar

Agregar casos que fijen el código de salida en los cinco escenarios (build roto,
suite rota, escena con `ERROR:`, escena colgada, Godot ausente). Tarea T-C16-04.
No crear un segundo verificador.

---

## 5. Autotests de escena

### 5.1 Qué hay

27 banderas, 15 archivos, 13 363 líneas. El despachador es
`game/Scripts/SelfTest.TryRun` (`SelfTest.cs:27`); tres banderas se difieren
después de `_Ready` porque necesitan un cuadro dibujado: `--click-test`,
`--fleet-test`, `--color-test`.

| archivo | líneas | banderas que resuelve |
| --- | ---: | --- |
| `SelfTest.Hud.cs` | 4 225 | `--hud-test` (33 familias) |
| `SelfTest.Flight.cs` | 1 902 | `--autotest`, `--node-test`, `--transfer-test`, `--burn-test`, `--abort-test`, `--eva-test`, `--mixed-test` |
| `SelfTest.Screens.cs` | 1 784 | no tiene bandera propia: es el cuerpo de `RunScreensTest(Node)` que invocan `--menu-test` (`Menu.cs:163`) y `--editor-test` |
| `SelfTest.World.cs` | 1 457 | `--world-test`, `--moon-test`, `--system-test`, `--design-test`, `--career-test`, `--mar-test`, `--perf-test` |
| `SelfTest.Fleet.cs` | 1 117 | `--fleet-test` (diferida tras `_Ready`) |
| `SelfTest.Save.cs` | 698 | `--save-test` |
| `SelfTest.Pause.cs` | 564 | `--pause-test` |
| `SelfTest.Base.cs` | 316 | `--base-test` |
| `SelfTest.Hub.cs` | 288 | `--hub-test` |
| `SelfTest.Revert.cs` | 245 | `--revert-test` |
| `SelfTest.Click.cs` | 229 | `--click-test` (parcial de `Main`, diferida) |
| `SelfTest.Color.cs` | 128 | `--color-test` (diferida) |
| `SelfTest.Teleport.cs` | 124 | `--teleport-test` |
| `SelfTest.Band.cs` | 99 | `--band-test` |
| `SelfTest.cs` | 187 | despacho de 24 banderas y `HasFlag` |

Las tres banderas restantes no viven en `SelfTest.*`: `--menu-test` en
`Menu.cs:163`, `--editor-test` en `Editor.cs`, `--hub-test` se despacha desde
`SelfTest.Hub.cs` pero se llama desde `Hub.cs`. Total: 24 + 3 = 27.

### 5.2 Límite

- **Requieren Godot 4.7.2 mono.** Sin él, `verify.ps1` sale con 1 y no se prueba
  nada de la capa de presentación. No hay integración continua.
- **Una escena por vez en toda la máquina**: comparten
  `%APPDATA%\Godot\app_userdata\Orbital Rocket Simulator` y se pisan los cuatro
  archivos del jugador (`analisis/CONTRATO-HANDOFF.md:90-98`).
- **No son pruebas de núcleo.** Una regla que vive en `game/` sólo se puede
  fijar abriendo Godot.

### 5.3 Cómo se amplía sin duplicar

No agregar autotests de escena para reglas que pueden vivir en el núcleo. El
movimiento correcto es el inverso: **extraer** la regla a `Ors.Core`, probarla con
`dotnet test` y dejar en la escena sólo el cableado. Tareas T-C13-05 a T-C13-08.

---

## 6. Pruebas de propiedades

### 6.1 Qué hay

| suite | casos | dominio | semilla | tolerancia |
| --- | ---: | --- | ---: | --- |
| `OrbitalPropertyTests` | 2 | elíptica, hiperbólica y casi parabólica; `rp ∈ [R, 5R]`; 1 de cada 10 muestras es una sonda no finita | `20261129` | energía `1e-8` J/kg (cota analítica `2.3e-8`) |
| `FlightPropertyTests` | 2 | Luna sin atmósfera; `rp ∈ [1.2R, 2R]`; `e ∈ [0.2, 0.6)` | `20261130` | `5·T·dt·μ²/rp⁴` = 2.43 J/kg; crecimiento del paso ≤ 3 |

Las cinco reglas de escritura están en `propiedades.md` §9. La más importante:
**el generador no reutiliza el código bajo prueba**
(`OrbitalPropertyTests.cs:30-33`).

### 6.2 Límite

- **Cuatro propiedades en total.** `propiedades.md` enumera 18, de las cuales 12
  no existen.
- **La propiedad de energía tolera el doble del paso**, no lo fija; sólo la
  comparación entre corridas lo detecta.
- **No hay generador compartido.** Cada suite escribe el suyo, que es correcto
  para la independencia pero duplica el andamiaje.

### 6.3 Cómo se amplía sin duplicar

Agregar propiedades a estas dos suites o crear una por módulo, con el mismo
patrón. **No** agregar una biblioteca de property-based testing (FsCheck,
CsCheck): las cuatro propiedades actuales no la necesitan y es una dependencia
nueva.

---

## 7. Guardas de texto y de dueño único

| guarda | archivo | qué impide |
| --- | --- | --- |
| ninguna clave falta | `tests/Ors.Core.Tests/LocalizationTests.cs:18` (`Assert.Empty(Localization.MissingKeys)`) | una tabla a la que le falta una clave |
| un solo dueño por texto | `tests/.../TextosConUnSoloDuenoTests.cs:36` | que el núcleo tenga una copia de una frase que ya vive en la tabla |
| sin acentos en texto de pantalla | ídem, `:74-76` | que la copia del núcleo reintroduzca «está», «usó», «perdió» |
| teclas fijas reservadas | `FixedKeysTests` | que una tecla fija se reasigne |

Límite: la guarda de «un solo dueño» cubre **las frases que alguien se acordó de
citar**. Una frase nueva copiada en el núcleo no se detecta hasta que alguien la
agrega a la prueba.

---

## 8. Auditorías documentales (fotos manuales)

| documento | qué audita | por qué es una foto |
| --- | --- | --- |
| `analisis/HUERFANOS.md` (40 KB) | miembros sin llamador | se escribió una vez; el código se movió |
| `analisis/HUERFANOS-REGLAS.md` | reglas sin consumidor | ídem |
| `analisis/AUDITORIA-COMENTARIOS.md` (19 KB) | comentarios que describen código viejo | ídem |
| `analisis/PROCEDENCIA.md` (59 KB) | origen de cada cifra dla referencia medida | ídem |
| `analisis/EVIDENCIAS-VIGENTES.md` | qué evidencia sigue válida | ídem |
| `analisis/COBERTURA-PIEZAS.md` (42 KB) | pieza por pieza contra la referencia | ídem |
| `analisis/AUDITORIA-CABLEADO*.md` (3 archivos) | qué miembro está cableado a qué | ídem |

Dos de estas fotos ya están vencidas y este inventario lo mide:
`ESTADO.md:72` declara huérfano a `ApplyReactionTranslation` y
`FlightSimulator.cs:621` lo llama; `ARQUITECTURA.md:174` declara sin llamador a
`BaseRules.Repair` y `ActivationZone.cs:685` lo llama.

**Cómo se amplía sin duplicar**: no escribir una foto nueva. La auditoría de
huérfanos se puede convertir en una prueba estática (leer el árbol y buscar
llamadores), que es lo que el ítem 190 ya pedía para el índice de auditorías.
Tareas T-C13-10 y T-C13-11.

---

## 9. Herramientas de proceso

| script | qué hace | límite |
| --- | --- | --- |
| `tools/cerrar.ps1` | build + suite + recuento de casos por suite + índice de auditorías, en una pasada; lee la lista de escenas de `verify.ps1` en vez de copiarla (`:29-33`) | escribe documentos de cifras; una unidad de auditoría no lo puede correr |
| `tools/aplicar-cambios.ps1` | aplica `analisis/cambios/*.md` en una sola pasada; `antes` es literal y si no aparece **no aplica** y sale con 1 | no resuelve conflictos entre fragmentos |
| `tools/integrar.ps1` | commit con rutas explícitas, merge `--no-ff`, borrado de worktree y rama | nunca resuelve un conflicto solo |
| `tools/nueva-unidad.ps1` | worktree + rama + índice CodeGraph | no valida que el worktree no exista ya |

105 archivos en `analisis/cambios/` (104 fragmentos más el `README.md` del
mecanismo). Ese es el mecanismo para tocar
documentos sin que dos unidades compitan por el mismo archivo
(`analisis/CONTRATO-HANDOFF.md:57-73`). Cualquier corrección documental de este
inventario debe ir por ahí.

---

## 10. Qué NO existe (y qué implicaría)

| mecanismo ausente | consecuencia | decisión |
| --- | --- | --- |
| integración continua | ninguna puerta corre sola; todo depende de que alguien invoque `verify.ps1` | **no** agregarla en C13–C18 sin decisión: es infraestructura, no auditoría |
| cobertura de código por líneas o ramas | la cifra es **desconocida**; se usa trazabilidad por requisitos | agregar un colector es una dependencia nueva; el plan lo permite sólo con autorización |
| corredor de mutación automático | la mutación cuesta una corrida por fila | C16, con autorización y medición |
| fuzzing con motor (AFL, libFuzzer) | no hay campaña masiva de entradas | C15 puede empezar con generadores propios en xUnit, sin dependencia |
| prueba del propio `verify.ps1` | el veredicto que sostiene los cierres no está verificado | T-C16-04 |
| prueba del propio `cobertura-mutacion.ps1` | la cifra que decide el cierre no está verificada | T-C16-03 |

La regla del plan es explícita: «justificar cualquier nueva dependencia y pedir
autorización cuando corresponda» (`planes/INVENTARIO.md:10`). Las seis filas de
arriba son, por eso, **decisiones**, no tareas automáticas.
