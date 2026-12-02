# C20-PROTOCOLO — Protocolo de medición de rendimiento

Ítem 637, adelanto de C20-A. Este documento **fija cómo se mide**, no mide.
**No califica nada** y **no acepta nada**: define qué número vale, qué número es
exploratorio y qué número no se puede afirmar. La aceptación de C20 es otra
unidad y necesita corridas hechas con este protocolo.

Unidad: `<repo>-worktrees\ors-c20-protocolo`. Fecha: 01/12/2026.

**Estado de esta unidad: no se ejecutó ninguna escena, ninguna suite y ningún
build.** Lo único que se corrió fueron comprobaciones de existencia de
herramientas (`--version`, una consulta WMI y el extractor de líneas aplicado a
la salida literal ya publicada en `analisis/pre19/PRE19-M.md:194-202`). No hay
cifras nuevas en este archivo, y no debe haberlas.

Leyenda de citas usadas en las tablas:

- `analisis/pre19/PRE19-M.md` — inventario previo de rendimiento (ítem 617).
- `game/Scripts/SelfTest.World.cs` — escena `RunPerformanceTest`.
- `analisis/CONTRATO-HANDOFF.md` — contrato de entrega y guardas de Godot.
- `analisis/TIEMPOS-TANDA.md` — registro de las ventanas medidas y de las
  violaciones de esas ventanas.

---

## 1. Qué se mide

### 1.1 Las nueve métricas de `--perf-test`

La escena `RunPerformanceTest` (`game/Scripts/SelfTest.World.cs:316`) imprime
**nueve métricas de tiempo**. Cada una con su unidad, su ventana interna, su
techo y su estabilidad:

| # | Métrica | Unidad | Ventana / muestra | Techo | Estabilidad | ¿Decide sin `--perfil`? |
|---|---|---|---|---|---|---|
| 1 | `fisica` | µs/paso | 20 000 pasos (`game/Scripts/SelfTest.World.cs:334`) | 12,0 (`:561`) | **depende de la máquina** | no |
| 2 | `rieles` | µs/salto | 2 000 saltos (`:359`) | 250,0 (`:562`) | **depende de la máquina** | no |
| 3 | `prediccion` | ms | 20 predicciones (`:380`) | 12,0 (`:563`) | **depende de la máquina** | no |
| 4 | `fisica29` | µs/paso | 1 000 pasos (`:397`) | 630,0 (`:564`) | **depende de la máquina** | no |
| 5 | `simple_descenso` | µs/paso | 1 000 pasos (`:397`) | **sin techo** | **depende de la máquina** | no (sólo informa) |
| 6 | `mecanicas` | µs/paso | 1 200 pasos (`:426`) | 320,0 (`:565`) | **depende de la máquina** | no |
| 7 | `rodadura` | µs/paso | 2 000 pasos (`:453`) | 75,0 (`:566`) | **depende de la máquina** | no |
| 8 | `terreno` | µs/tramo | 100 tramos (`:487`) | 330,0 (`:567`) | **depende de la máquina** | no |
| 9 | `consulta` | µs/altura | 8 000 consultas = 100 × 80 (`:487-488`) | 0,36 (`:568`) | **depende de la máquina** | no |

La tabla anterior reproduce `analisis/pre19/PRE19-M.md:51-61`; los techos son
constantes del código (`game/Scripts/SelfTest.World.cs:561-568`) y **no se
inventan ni se ajustan en este protocolo**. El margen medido el 01/12/2026 está
en `analisis/pre19/PRE19-M.md:206-215`.

Los ocho techos se combinan en `budgetOk`
(`game/Scripts/SelfTest.World.cs:608-615`). `simple_descenso` **no participa** de
`budgetOk` (`:608-615` no lo menciona): se informa y no puede hacer fallar una
corrida. Su valor sirve para comparar la nave del catálogo (`fisica29`) contra el
cohete de demostración en el mismo vuelo.

### 1.2 Por qué las nueve dependen de la máquina

Las nueve son ventanas de 4 a 8 ms, y una pausa del planificador o del
recolector las infla sin que el código empeore
(`analisis/pre19/PRE19-M.md:82-84`; comentario en
`game/Scripts/SelfTest.World.cs:598-607`). El propio código lo dejó medido: con
carga, **2 de 8 corridas** dieron `consulta=0,49` contra un techo de `0,36` sin
que se moviera ninguna otra métrica ni el digest
(`game/Scripts/SelfTest.World.cs:602-604`).

`terreno` y `consulta` son las dos más frágiles, y el código lo documenta como
tal: se vieron picos de **389,6 µs/tramo** y **2,04 µs/altura** por una pausa
(`game/Scripts/SelfTest.World.cs:554-559`). `fisica`, `rieles` y `prediccion` se
remidieron con carga y subieron hasta 2,5 veces (`:537-541`).

Consecuencia operativa: **ninguna de las nueve se compara entre máquinas**. Se
compara la misma máquina contra sí misma, en la misma ventana, contra su techo.

### 1.3 Lo estable: no es métrica, es condición de validez

Estos campos **no dependen de la máquina y deciden siempre**, con o sin
`--perfil` (`analisis/pre19/PRE19-M.md:72-80`):

| Campo | Valor esperado | Fuente |
|---|---|---|
| `cuerpos` | 40 | `game/Scripts/SelfTest.World.cs:590` |
| `piezas` | 30/30 | `:590` |
| `pasos` | 5200/5200 | `:591` |
| `altura_media` | 1049.864 | `:592` |
| `cache` / `acierto` | 64/64 / True | `:593` |
| `digest` | `1713c240` | `:273`, `:596` |
| `booster`, `globo`, `rueda`, `valida`, `cacheBounded` | True | `:621-627` |

El digest es FNV-1a de 32 bits del resumen (`:595`), contrastado con
`ExpectedSummaryDigest = "1713c240"` (`:273`). **Un digest distinto pone el
código de salida en 1 siempre**, con o sin `--perfil`
(`analisis/pre19/PRE19-M.md:86-88`): eso no es un problema de rendimiento y este
protocolo no lo trata como tal.

Dos trampas de lectura, para que el extractor no confunda campos:

- `altura_media` se imprime **dos veces**: `1049,9 m` en la línea de terreno
  (`game/Scripts/SelfTest.World.cs:528`) y `1049.864` en el resumen (`:592`, con
  punto decimal y cultura invariante, `:573-577`). **Sólo la del resumen entra al
  digest** (`:589-595`).
- `rodadura` y `rodadura_pasos` conviven en la misma línea (`:478-480`). El
  extractor debe anclar en `rodadura=` y no en `rodadura_pasos=`.

### 1.4 Escenarios reales de fotograma (`--fps-instrument`, `C20.md:8`)

Desde el ítem 728 (`src/Ors.Core/Telemetry/FrameTimeCounter.cs`, `game/Scripts/SelfTest.Fps.cs`),
el repositorio cuenta con instrumento real de fotograma en ventana (`--fps-instrument`,
sin `--headless`, pidiendo `VSyncMode.Disabled` durante la captura y restituyéndolo en
`finally`). Mide tiempos de pared cuadro a cuadro (`Time.GetTicksUsec`), descarta
`calentamiento_s = 2,0` s y reporta `fps_medios`, `fps_minimo` (peor cuadro) y `fps_p99`
(percentil 99). Sin ventana devuelve `FPSTEST NO_MEDIDO` con código `2`.

Escenarios reales fijados para cubrir `C20.md:8` (`--fps-escenario=<nombre>`):

| Escenario | Escena / estado congelado | Qué mide |
|---|---|---|
| `vuelo` (por defecto) | `Main.tscn` en vuelo libre inicial | Línea base del bucle de juego dibujado + HUD |
| `lanzamiento` | `Main.tscn` con motores encendidos y acelerador al 100 % | Dibujo + física de empuje, consumo y columna en ascenso |
| `mapa` | `Main.tscn` en vista de mapa orbital (`MapMode = true`) | Trazado de cónicas, banda opaca del HUD y etiquetas del mapa |
| `warp` | `Main.tscn` en órbita de 100 km con timewarp activo + mapa | Propagación sobre rieles y render orbital acelerado |
| `flota` | `Main.tscn` con 3 naves de 30 piezas del catálogo en órbita + mapa | Múltiples objetos simulados y dibujados simultáneamente |
| `menu` | `Menu.tscn` en reposo | Escena de inicio en ventana |
| `editor` | `Editor.tscn` con diseño representativo de 30 piezas del catálogo | Paleta, rejilla, validación estructural y estado del editor |

Criterio de aprobación fijado **antes** de medir (`DECISIONES-APROBADAS-02DIC.md:25`):
**60,0 FPS objetivo** (presupuesto de cuadro `1000 / 60 = 16,67 ms`), exigiendo en la
campaña primaria (`vuelo`, 1 corrida de calentamiento descartada + 5 medidas a 1280×720
en `gl_compatibility`) **mediana ≥ 60,0 FPS** y **ninguna corrida < 60,0 FPS**. Los
escenarios complementarios (`lanzamiento`, `mapa`, `warp`, `flota`, `menu`, `editor`) se
miden con 1 corrida de calentamiento descartada y 5 corridas medidas por escenario,
en las mismas condiciones de exclusividad. El calentamiento de 2 s que descarta el
instrumento dentro de cada corrida no sustituye la corrida de calentamiento descartada.

La solicitud `vsync_solicitado=disabled` no demuestra que VSync esté efectivamente
desactivado. Sin mediciones reales válidas o sin prueba de que VSync estuvo desactivado,
el resultado de FPS queda **NO_MEDIDO**, aunque el instrumento informe `ok=True`.

---

## 2. Con qué instrumento

### 2.1 Disponible

| Instrumento | Qué entrega | Fuente |
|---|---|---|
| `[System.Diagnostics.Stopwatch]` de PowerShell alrededor de cada proceso | reloj de pared por corrida (s) | `analisis/pre19/PRE19-M.md:96-97` |
| `dotnet build <slnx absoluto> -v q --nologo` | compilación única, fuera de la ventana cronometrada | `analisis/pre19/PRE19-M.md:99-100` |
| `dotnet test <csproj absoluto> --no-build` | suite sin recompilar; 1174 pruebas de referencia | `analisis/pre19/PRE19-M.md:98` |
| `Stopwatch` interno de `--perf-test` | las nueve métricas en µs/ms sobre bucles acotados | `analisis/pre19/PRE19-M.md:106-107` |
| `PERFTEST digest` | veredicto estable, byte a byte, entre versiones | `game/Scripts/SelfTest.World.cs:273`, `:596` |
| `Get-Process` (`CPU`, `WorkingSet64`) y `Get-CimInstance Win32_Process` | costo y memoria del proceso | `analisis/pre19/PRE19-M.md:101-102` |
| `Win32_Processor.LoadPercentage`, `Win32_OperatingSystem.FreePhysicalMemory` | estado de carga de la máquina | `analisis/pre19/PRE19-M.md:103-104` |
| `Get-Process Godot*` | guarda de exclusividad de escenas | `analisis/pre19/PRE19-M.md:105` |
| `FrameTimeCounter` (`--fps-instrument`) | `fps_medios`, `fps_minimo` y `fps_p99` en ventana real | `src/Ors.Core/Telemetry/FrameTimeCounter.cs`, `game/Scripts/SelfTest.Fps.cs` |

El instrumento central de determinismo es el **digest** (`--perf-test`); el instrumento
primario de fluidez es `--fps-instrument` en ventana real.

### 2.2 Ausente — no se inventa

Documentado en `analisis/pre19/PRE19-M.md:109-120`:

- **Profiler** de CPU o memoria: no hay `dotnet-trace` ni `dotnet-counters`
  instalado, ni perfilador de Godot configurado. El perfil da totales por bucle,
  no atribución por función.
- **Contadores de GPU**: la GPU es integrada (Iris Xe, sin VRAM dedicada,
  `analisis/pre19/PRE19-M.md:36-38`) y el juego no expone ninguno.
- **Contadores de hardware**: temperatura, frecuencia efectiva, energía.

**Actualización C20-A (02/12/2026):** la carencia previa de captura de FPS/tiempo de
cuadro quedó resuelta con `FrameTimeCounter.cs` (`ContadorDeCuadrosTests.cs`) y
`--fps-instrument` en `SelfTest.Fps.cs` (§1.4). `--perf-test` sigue midiendo costo
de simulación del núcleo en µs/ms en `--headless`, y `--fps-instrument` mide el
fotograma real en ventana.

### 2.3 Comprobación de existencia (hecha en esta unidad, no es medición)

`text
Godot_v4.7.2-stable_mono_win64_console.exe --version
  -> 4.7.2.stable.mono.official.ed1daf0bf
dotnet --version
  -> 10.0.301
(Win32_Processor).LoadPercentage
  -> 15
FreePhysicalMemory
  -> 2,34 GB
`

Los dos binarios y las dos consultas WMI existen y responden. **Ninguno de esos
comandos ejecutó una escena ni produjo una cifra de rendimiento.** La consulta
WMI se tomó sólo para confirmar que el instrumento de carga responde.

En este worktree el ensamblado de la escena **no existe todavía**:

`text
<repo>-worktrees\ors-c20-protocolo\game\.godot\mono\temp\bin\Debug\Ors.Game.dll
  -> AUSENTE
`

Es exactamente la precondición de `analisis/CONTRATO-HANDOFF.md:82-85`: sin esa
DLL la escena **no falla, queda viva para siempre** sin código de salida. Por eso
el paso 2 del procedimiento es obligatorio, y por eso esta unidad no lanzó nada.

---

## 3. Cuántas repeticiones y cómo se reporta la dispersión

### 3.1 Cantidad

- **1 corrida de calentamiento, descartada.** Paga la importación inicial y el
  arranque del proyecto: la primera escena de un proyecto sin caché costó
  **1,86 s** contra **0,88 s** después (`analisis/TIEMPOS-TANDA.md:98-101`;
  `analisis/pre19/PRE19-M.md:135-138`).
- **5 corridas medidas por escenario de FPS**, además del calentamiento descartado
  (§1.4). Con menos de 5 corridas válidas, ese escenario queda `NO_MEDIDO`.
- Para **`--perf-test`**, 5 corridas medidas. Mínimo aceptable: **3**, que es lo que el inventario
  previo dejó como pendiente para `--perf-test`
  (`analisis/pre19/PRE19-M.md:229-230`). Con menos de 3 corridas válidas el
  resultado es `NO_MEDIDO`.

El número de repeticiones es **decisión de este protocolo**, no un umbral tomado
del código. No se cambia a mitad de una campaña.

### 3.2 Reporte

Por cada una de las nueve métricas se reporta **mediana y rango**, nunca un solo
número:

| Estadístico | Definición |
|---|---|
| mediana | valor central de las N corridas (con N par, promedio de los dos centrales) |
| mínimo | menor valor observado |
| máximo | mayor valor observado |
| rango | `máximo − mínimo`, en la unidad de la métrica |
| amplitud relativa | `rango / mediana`, como factor (informativa, sin corte numérico) |

La mediana es el número principal porque una sola pausa del planificador arrastra
la media. El rango es obligatorio: un número único no dice si el costo es estable.

Precedente de forma: la suite se reportó con mínimo, máximo y rango
(`analisis/pre19/PRE19-M.md:182-185`) y el propio inventario advirtió que **una
sola corrida no permite afirmar dispersión**
(`analisis/pre19/PRE19-M.md:218-220`).

### 3.3 Prohibiciones de reporte

- **No se descarta una corrida porque salió mal.** Si una corrida da
  `presupuesto=fuera`, se reporta con las demás y el estado de la ventana. Se
  repite la campaña entera en una ventana más limpia; no se recorta la muestra.
- **No se reporta la mediana como si fuera el veredicto.** El código decide por
  corrida (`game/Scripts/SelfTest.World.cs:608-615`, `:635`). La mediana describe,
  no aprueba.
- **No se reporta un número sin el estado de carga de la ventana**: una medición
  sin ese dato no vale (`analisis/pre19/PRE19-M.md:139-140`).

---

## 4. Cómo se evita la carga ajena

### 4.1 Las cuatro reglas

1. **Una escena por máquina.** Todos los worktrees comparten
   `%APPDATA%\Godot\app_userdata\Orbital Rocket Simulator`; dos escenas en
   paralelo se pisan `ajustes.json`, `partida.json`, `desafios.json` y
   `carrera.json` (`analisis/CONTRATO-HANDOFF.md:90-95`;
   `analisis/pre19/PRE19-M.md:128-132`). Antes de lanzar: `Get-Process Godot*`; si
   hay uno ajeno vivo, **esperar**.
2. **Sin campañas ni ventanas en paralelo.** Nada de `tools/verify.ps1` completo
   ni `tools/cerrar.ps1` mientras se mide una escena o la suite
   (`analisis/pre19/PRE19-M.md:133-134`). `verify.ps1` corre `--perf-test` dentro
   de la puerta (`tools/verify.ps1:1615-1636`): una puerta en paralelo **es** una
   escena en paralelo.
3. **`LoadPercentage` antes y después.** Se toma una muestra antes de la primera
   corrida y otra al cerrar la última, y ambas se declaran junto con la RAM libre
   (`analisis/pre19/PRE19-M.md:103-104`, `:139-140`). Una sola lectura no describe
   la ventana.
4. **Ventana de reposo.** Build y arranque de `dotnet` **fuera** de la ventana
   cronometrada; una corrida de calentamiento descartada paga la importación
   inicial (`analisis/pre19/PRE19-M.md:135-138`).

Definición operativa de **ventana limpia**, sin cortes numéricos: no hay proceso
`Godot` que no sea el de la corrida, no hay campaña ni puerta en paralelo, no hay
proceso ajeno en bucle de CPU, y el `LoadPercentage` declarado antes y después no
muestra una suba sostenida respecto de la línea base que se declare al abrir la
ventana. Ante la duda, la ventana **no es limpia**: se trata como exploratoria.

### 4.2 Violaciones ya ocurridas (registradas, no supuestas)

| Violación | Qué costó | Fuente |
|---|---|---|
| **16 procesos ajenos en bucle de CPU** aparecieron a las 19:41:22 sobre los 8 hilos lógicos | toda cifra posterior inflada **2× a 3×**; se excluyó del informe | `analisis/TIEMPOS-TANDA.md:14-27`; `analisis/pre19/PRE19-M.md:144-146` |
| **19 procesos `dotnet` quemando CPU** en la segunda medición | `cerrar.ps1` midió **443,7 s** con carga contra **51,2 s** en reposo: **8,7 veces** | `analisis/TIEMPOS-TANDA.md:177-208`; `analisis/pre19/PRE19-M.md:147-149` |
| **Dos escenas superpuestas** el 01/12/2026 | se borraron `partida.json` y `desafios.json` del jugador; hubo que restaurarlos | `analisis/CONTRATO-HANDOFF.md:93-95`; `analisis/pre19/PRE19-M.md:150-152` |
| **La propia ventana de PRE19-M no fue reposo puro** | 4 unidades leyendo, `LoadPercentage=28`, RAM libre ~1,6–2,1 GB; los tiempos por debajo de ~1 s no son concluyentes | `analisis/pre19/PRE19-M.md:153-157` |

La cuarta fila es la más importante para C20: **el inventario previo no alcanza
para calificar un presupuesto**. Su corrida de `--perf-test` fue una sola y en
reposo parcial (`analisis/pre19/PRE19-M.md:218-220`).

### 4.3 Regla de los quemadores ajenos

Los procesos del bucle tienen una forma reconocible:

`text
"dotnet"...\pwsh.dll -NoProfile -Command $x=0.0; for($i=1;;$i++){ $x += [math]::Sqrt($i) }
`

(`analisis/TIEMPOS-TANDA.md:17-19`). Si aparecen, **no se mide**. **No se
terminan sin autorización explícita del propietario**: en la segunda medición se
terminaron sólo los 19 del bucle y con autorización
(`analisis/TIEMPOS-TANDA.md:180-182`).

---

## 5. PASS, FAIL y NO_MEDIDO

| Estado | Qué exige exactamente |
|---|---|
| **PASS de rendimiento (`--perf-test`)** | N ≥ 3 corridas en **ventana limpia**, todas con `perfil=si`, todas con `PERFTEST OK`, `digest=ok` y `presupuesto=ok`; las nueve métricas reportadas con mediana y rango; estado de carga declarado antes y después. |
| **FAIL de rendimiento** | Al menos una corrida en ventana limpia con `perfil=si` imprime `presupuesto=fuera` (y `code=1`). Se reporta **esa corrida** con su métrica y su margen; no se descarta ni se compensa con la mediana. |
| **FAIL funcional** | `digest` ≠ `1713c240` o `ok=False`. Sale con código 1 **con o sin `--perfil`** (`analisis/pre19/PRE19-M.md:86-88`). No es rendimiento: este protocolo no lo califica como tal. |
| **NO_MEDIDO (`--perf-test`)** | Cualquiera de: falta `--perfil`; la ventana tuvo carga ajena; menos de 3 corridas válidas; la DLL de la escena ausente o la escena no terminó; el digest no se pudo leer. Para FPS rigen además las condiciones de §1.4. |

### 5.1 Un presupuesto sin `--perfil` no decide

`profileDecides = HasFlag("--perfil")` (`game/Scripts/SelfTest.World.cs:629`) y
`ok = invariantOk && (budgetOk || !profileDecides)` (`:635`). Sin `--perfil`, una
corrida dentro del presupuesto y una fuera **imprimen el mismo código de salida**;
sólo cambia el texto `presupuesto=ok|fuera` (`:641-642`). Por lo tanto:

- **Una corrida sin `--perfil` nunca es PASS de rendimiento.** Es, como mucho,
  dato exploratorio, y su presupuesto se lee del texto, no del código de salida.
- `tools/verify.ps1` sin `-Perfil` informa ese caso como `[perfil]` y no lo hace
  decidir (`tools/verify.ps1:1667-1684`): una puerta verde **no** es una medición
  de rendimiento.

### 5.2 Una medición con carga ajena es exploratoria, no calificante

Si la ventana no es limpia, el número se publica como **exploratorio** con la
carga declarada, y **no puede sostener un PASS ni un FAIL**. Motivo medido: con
carga, el cierre pasó de 51,2 s a 443,7 s, **8,7 veces**
(`analisis/TIEMPOS-TANDA.md:201-208`), y 2 de 8 corridas de `--perfil` dieron
`consulta` fuera de techo sin cambio de código
(`game/Scripts/SelfTest.World.cs:602-604`).

### 5.3 Lo que este protocolo no puede declarar

- **Uso de GPU**: no hay contadores internos (§2.2). Los FPS y tiempos de cuadro
  requieren medición real en ventana y prueba de VSync desactivado (§1.4).
- **Comparación con otra máquina**: las nueve métricas son locales (§1.2).
- **Atribución de costo a una función**: no hay profiler (§2.2).

---

## 6. Procedimiento exacto

Repetible sin leer el resto del informe. Todos los comandos son PowerShell, todas
las rutas son absolutas (`analisis/CONTRATO-HANDOFF.md:99-116`): una ruta relativa
puede compilar o escribir **otra copia** del repositorio.

Variables de la campaña. `$raiz` es el worktree de la unidad que mide:

`powershell
$raiz  = '<repo>-worktrees\<unidad>'
$godot = Join-Path $env:LOCALAPPDATA 'Programs\Godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe'
$dir   = Join-Path $env:LOCALAPPDATA 'Temp\opencode\c20-perf\' + (Get-Date -Format 'yyyyMMdd-HHmmss')
New-Item -ItemType Directory -Force -Path $dir | Out-Null
`

La salida de la campaña va a `%LOCALAPPDATA%\Temp\opencode\c20-perf\..., **fuera
del repositorio**, para no ensuciar el árbol ni la superficie de escritura.

### Paso 1 — Guarda de exclusividad

`powershell
Get-Process Godot* -ErrorAction SilentlyContinue | Select-Object Id, ProcessName, StartTime
Get-CimInstance Win32_Process -Filter "Name='dotnet.exe'" | Select-Object ProcessId, CommandLine
`

- La primera consulta debe salir **vacía**. Si hay un `Godot` vivo que no es de
  esta corrida, **esperar** (`analisis/CONTRATO-HANDOFF.md:95-98`).
- En la segunda, buscar el bucle `for($i=1;;$i++)` de §4.3. Si aparece, **no se
  mide** y no se termina sin autorización del propietario.

### Paso 2 — Build único, fuera de la ventana

`powershell
dotnet build "$raiz\Ors.slnx" -v q --nologo
`

Esperado: código de salida **0** y `0 Errores`. Advertencia preexistente
conocida: `TelemetryTests.cs(232,9): warning xUnit2013`
(`analisis/pre19/PRE19-M.md:170-172`). Cualquier otra advertencia se reporta.

### Paso 3 — Verificar el ensamblado de la escena (obligatorio)

`powershell
$dll = Join-Path $raiz 'game\.godot\mono\temp\bin\Debug\Ors.Game.dll'
if (-not (Test-Path -LiteralPath $dll)) { throw 'NO_MEDIDO: falta Ors.Game.dll' }
(Get-Item -LiteralPath $dll).LastWriteTime
(Get-FileHash -LiteralPath $dll -Algorithm SHA256).Hash
`

Sin esa DLL la escena **no falla: queda viva para siempre**
(`analisis/CONTRATO-HANDOFF.md:82-85`). El hash se guarda y se vuelve a tomar al
cerrar: si no cambió donde se esperaba, se compiló otra copia
(`analisis/CONTRATO-HANDOFF.md:114-116`).

### Paso 4 — Función de corrida

Cada corrida se ejecuta **sola**, en primer plano, con tope de tiempo y con el
reloj de pared alrededor del proceso:

`powershell
function Correr-PerfTest {
    param([Parameter(Mandatory)][string]$Etiqueta)
    $out   = Join-Path $dir "$Etiqueta.out.txt"
    $err   = Join-Path $dir "$Etiqueta.err.txt"
    $argv  = @('--headless', '--path', (Join-Path $raiz 'game'), '--quit-after', '200000', '--', '--perf-test', '--perfil')
    $reloj = [System.Diagnostics.Stopwatch]::StartNew
    $p = Start-Process -FilePath $godot -ArgumentList $argv -NoNewWindow -PassThru `
                       -RedirectStandardOutput $out -RedirectStandardError $err
    if (-not $p.WaitForExit(180000)) { throw "NO_MEDIDO: $Etiqueta supero 180 s" }
    $reloj.Stop
    $lineas = Get-Content -LiteralPath $out -Encoding UTF8
    [pscustomobject]@{
        Etiqueta    = $Etiqueta
        Codigo      = $p.ExitCode
        RelojSeg    = [math]::Round($reloj.Elapsed.TotalSeconds, 2)
        Digest      = (@($lineas | Select-String -Pattern 'digest=(?<v>[0-9a-f]{8})' -AllMatches | ForEach-Object { $_.Matches } | ForEach-Object { $_.Groups['v'].Value }) -join ',')
        Perfil      = (@($lineas | Select-String -Pattern 'perfil=(?<v>si|no)' | ForEach-Object { $_.Matches } | ForEach-Object { $_.Groups['v'].Value }) -join ',')
        Presupuesto = (@($lineas | Select-String -Pattern 'presupuesto=(?<v>ok|fuera)' | ForEach-Object { $_.Matches } | ForEach-Object { $_.Groups['v'].Value }) -join ',')
        Veredicto   = (@($lineas | Select-String -Pattern '^PERFTEST (OK|FALLIDO)$').Line -join ',')
        Errores     = (@($lineas | Select-String -Pattern '^(ERROR|SCRIPT ERROR)').Line -join ' | ')
    }
}
`

`--perfil` va **después** del separador `--`, como lo agrega
`tools/verify.ps1:1627-1631`. `--quit-after 200000` es el tope obligatorio
(`analisis/CONTRATO-HANDOFF.md:86`); el tope externo de 180 s cubre el caso de la
DLL ausente, en el que la escena no consume fotogramas.

### Paso 5 — Calentamiento descartado

`powershell
Correr-PerfTest -Etiqueta 'calentamiento' | Format-List
`

Se **descarta** salvo por un dato: que termine y que su `Veredicto` sea
`PERFTEST OK`. Si no termina o da `FALLIDO`, parar: el problema es funcional, no
de rendimiento.

### Paso 6 — Cinco corridas medidas

`powershell
$corridas = @
foreach ($i in 1..5) {
    Get-CimInstance Win32_Processor | Select-Object -First 1 -ExpandProperty LoadPercentage
    $corridas += Correr-PerfTest -Etiqueta ('corrida{0}' -f $i)
    (Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory / 1MB
}
$corridas | Format-Table -AutoSize
`

Cada iteración imprime el `LoadPercentage` **antes** de lanzar y la RAM libre
**después**; ambos quedan en el registro de la campaña. Las cinco corridas son
**secuenciales**: nunca dos en paralelo (§4.1).

Salida esperada, con números que cambian por corrida
(forma literal observada en `analisis/pre19/PRE19-M.md:194-202`):

`text
PERFTEST fisica=<v> us/paso rieles=<v> us/salto prediccion=<v> ms  cuerpos=40
PERFTEST fisica29=<v> us/paso simple_descenso=<v> us/paso piezas=30/30 valida=True pasos=1000/1000
PERFTEST mecanicas=<v> us/paso rodadura=<v> us/paso booster=True globo=True rueda=True pasos=1200/1200 rodadura_pasos=2000/2000
PERFTEST terreno=100 tramos (<v> us/tramo) consulta=<v> us/altura altura_media=<v> m cache=64/64 acierto=True
PERFTEST veredicto digest=ok presupuesto=<ok|fuera> perfil=si
PERFTEST resumen cuerpos=40 piezas=30/30 pasos=5200/5200 altura_media=1049.864 cache=64/64 acierto=True ok=True digest=1713c240
PERFTEST OK
`

Invariantes que **no** pueden cambiar: `cuerpos=40`, `piezas=30/30`,
`pasos=1000/1000`, `pasos=1200/1200`, `rodadura_pasos=2000/2000`,
`pasos=5200/5200`, `altura_media=1049.864`, `cache=64/64`, `acierto=True`,
`ok=True`, `digest=1713c240`, `perfil=si` (§1.3).

### Paso 7 — Extracción y agregación

`powershell
$MAPA = [ordered]@{
    fisica          = 'fisica=(?<v>\d+(?:[.,]\d+)?) us/paso'
    rieles          = 'rieles=(?<v>\d+(?:[.,]\d+)?) us/salto'
    prediccion      = 'prediccion=(?<v>\d+(?:[.,]\d+)?) ms'
    fisica29        = 'fisica29=(?<v>\d+(?:[.,]\d+)?) us/paso'
    simple_descenso = 'simple_descenso=(?<v>\d+(?:[.,]\d+)?) us/paso'
    mecanicas       = 'mecanicas=(?<v>\d+(?:[.,]\d+)?) us/paso'
    rodadura        = 'rodadura=(?<v>\d+(?:[.,]\d+)?) us/paso'
    terreno         = 'terreno=\d+ tramos \((?<v>\d+(?:[.,]\d+)?) us/tramo\)'
    consulta        = 'consulta=(?<v>\d+(?:[.,]\d+)?) us/altura'
}

function Leer-Metricas {
    param([Parameter(Mandatory)][string]$Texto)
    $r = [ordered]@{}
    foreach ($k in $MAPA.Keys) {
        $m = [regex]::Match($Texto, $MAPA[$k])
        $r[$k] = if ($m.Success) {
            [double]::Parse(($m.Groups['v'].Value -replace ',', '.'), [System.Globalization.CultureInfo]::InvariantCulture)
        } else { $null }
    }
    [pscustomobject]$r
}

function Resumen-Metrica {
    param([double[]]$Valores)
    $o = @($Valores | Sort-Object); $n = $o.Count
    $mediana = if ($n % 2 -eq 1) { $o[[int](($n - 1) / 2)] } else { ($o[$n / 2 - 1] + $o[$n / 2]) / 2 }
    [pscustomobject]@{
        N = $n; Mediana = $mediana; Minimo = $o[0]; Maximo = $o[$n - 1]
        Rango = [math]::Round($o[$n - 1] - $o[0], 4)
        Amplitud = if ($mediana -gt 0) { [math]::Round(($o[$n - 1] - $o[0]) / $mediana, 3) } else { $null }
    }
}

$textos = 1..5 | ForEach-Object { Get-Content -LiteralPath (Join-Path $dir ("corrida{0}.out.txt" -f $_)) -Encoding UTF8 -Raw }
$filas  = @($textos | ForEach-Object { Leer-Metricas -Texto $_ })

foreach ($k in $MAPA.Keys) {
    $s = Resumen-Metrica -Valores @($filas | ForEach-Object { $_.$k })
    '{0,-15} mediana={1} rango={2} (min={3} max={4} amplitud={5}x)' -f $k, $s.Mediana, $s.Rango, $s.Minimo, $s.Maximo, $s.Amplitud
}
`

Este extractor y este agregador se probaron aplicados a la salida literal de
`analisis/pre19/PRE19-M.md:194-202`: las nueve métricas se leen sin confundir
`fisica` con `fisica29` ni `rodadura` con `rodadura_pasos`, y la mediana par e
impar resuelve bien. **No se ejecutó ninguna escena para esa prueba.**

### Paso 8 — Cierre de la ventana

`powershell
Get-Process Godot* -ErrorAction SilentlyContinue | Select-Object Id, ProcessName, StartTime
(Get-CimInstance Win32_Processor | Select-Object -First 1 -ExpandProperty LoadPercentage)
(Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory / 1MB
(Get-FileHash -LiteralPath $dll -Algorithm SHA256).Hash
`

Criterio: **ningún Godot vivo**; la carga declarada; el hash igual al del paso 3.
Un Godot huérfano de un worktree borrado sigue corriendo contra una ruta que ya no
existe (`analisis/CONTRATO-HANDOFF.md:96-98`).

### Paso 9 — Reporte

El informe de la campaña pega, como mínimo:

`text
ventana: inicio <hh:mm:ss> fin <hh:mm:ss>
carga: LoadPercentage antes=<n> despues=<n>; RAM libre antes=<x> GB despues=<y> GB
exclusividad: Get-Process Godot* -> <vacio | lista>
build: <linea literal>; dll sha256 <hash>
calentamiento: <descartado, codigo=<n>>
corridas: N=<n>; codigos=<...>; veredictos=<...>; perfil=<...>

| metrica | unidad | techo | mediana | rango | min | max | amplitud |
|---|---|---|---|---|---|---|---|
| fisica | us/paso | 12,0 |... |... |... |... |... |
|... (las nueve)... |

PERFTEST <lineas literales de la mejor y de la peor corrida>
estado: PASS de rendimiento | FAIL de rendimiento | FAIL funcional | NO_MEDIDO
`

Sin la tabla de las nueve métricas con mediana y rango, el reporte está
incompleto, aunque el código de salida sea 0.

---

## 7. Límites de este protocolo

1. **No mide contadores internos de GPU.** Sólo mide tiempos totales de cuadro en ventana
   (`--fps-instrument`) y bucles del núcleo (`--perf-test`).
2. **No compara máquinas.** Las métricas temporales son locales (§1.2); sólo el digest
   es invariante entre máquinas.
3. **No atribuye costo a funciones.** No hay profiler (§2.2).
4. **No decide la aceptación de C20.** Este documento prepara la medición; la
   aceptación necesita corridas hechas con él y un FAIL/PASS emitido por un auditor
   independiente (`C20-R`).
5. **No ajusta techos ni el objetivo de 60 FPS.** Los techos son constantes del código
   (`game/Scripts/SelfTest.World.cs:561-568`) y el objetivo de 60 FPS queda congelado
   antes de ejecutar `C20-B` (`DECISIONES-APROBADAS-02DIC.md:25`). Cambiarlos es
   decisión explícita, no ajuste de protocolo.

---

## Key Learnings

- El único número comparable entre máquinas es el `digest=1713c240`; las nueve
  métricas de tiempo son locales y su presupuesto **sólo decide con `--perfil`**
  (`game/Scripts/SelfTest.World.cs:629-635`).
- Para FPS hacen falta 5 corridas medidas por escenario y una corrida de
  calentamiento descartada (§1.4). Para `--perf-test`, el mínimo es 3 y se
  prevén 5, con mediana y rango y calentamiento descartado
  (`analisis/pre19/PRE19-M.md:218-220`, `:229-230`).
- La carga ajena ya invalidó una campaña entera (2× a 3×) y borró partidas del
  jugador: la guarda de exclusividad y el `LoadPercentage` antes/después no son
  ceremonia, son la diferencia entre un número y un dato exploratorio
  (`analisis/TIEMPOS-TANDA.md:14-27`, `analisis/CONTRATO-HANDOFF.md:93-95`).
