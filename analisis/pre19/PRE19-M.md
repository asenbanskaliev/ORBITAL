# PRE19-M — Inventario de rendimiento y recursos

Ítem 617. Paquete V3.2, previo a C20. Este documento **sólo mide e inventaría**:
no cambia código, pruebas, umbrales ni escenas.

Worktree: `<repo>-worktrees\ors-pre19-m`.
Fecha de la medición: 01/12/2026.
Ventana: máquina con las otras cuatro unidades **leyendo**; sin Godot vivo antes
ni después; build y escena corridos uno por vez.

---

## 1. Hardware real de esta máquina

Leído con `Get-CimInstance` (WMI), no inventado. Lo que WMI no informa con
fiabilidad se dice explícitamente.

| Componente | Valor observado | Fuente |
|---|---|---|
| Sistema operativo | Windows 11 Home 10.0.26200 (build 26200) | `Win32_OperatingSystem` |
| CPU | Intel Core i7-1165G7 @ 2,80 GHz | `Win32_Processor.Name` |
| Núcleos | **4 físicos / 8 lógicos** | `NumberOfCores` / `NumberOfLogicalProcessors` |
| Reloj máximo | 2701 MHz | `Win32_Processor.MaxClockSpeed` |
| Arquitectura | 64 bits | `Win32_OperatingSystem.OSArchitecture` |
| RAM total | **11,65 GB** | `Win32_ComputerSystem.TotalPhysicalMemory` |
| RAM libre al medir | 1,64–2,14 GB (18 % o menos) | `FreePhysicalMemory` |
| GPU | Intel Iris Xe Graphics (integrada) | `Win32_VideoController` |
| GPU virtual | AnyViewerIddDriver Device (pantalla remota) | `Win32_VideoController` |
| VRAM | **no fiable**: WMI informó 0,12 GB / 0 GB | `Win32_VideoController.AdapterRAM` |
| SDK.NET | 10.0.301 (también 8.0.404) | `dotnet --list-sdks` |
| Runtime.NET | Microsoft.NETCore.App 8.0.11 (net8.0) | `dotnet --list-runtimes` |
| Godot | 4.7.2 mono console | ruta en `%LOCALAPPDATA%\Programs\Godot\...` |

Notas de fidelidad:

- La GPU es **integrada** (Iris Xe): no hay VRAM dedicada. `AdapterRAM` de WMI
  topa en 4 GB y aquí devolvió 0,12 GB / 0 GB, así que **no se usa como cifra**;
  se anota como "integrada, sin VRAM dedicada".
- La RAM libre es el dato que más condiciona esta máquina: con 11,65 GB totales
  y ~1,9 GB libres durante la medición, el recolector y el paginado influyen.
- No hay GPU dedicada, y por eso no hay contador de GPU (ver §3).

---

## 2. Qué mide hoy `--perf-test`

La escena `RunPerformanceTest` (`game/Scripts/SelfTest.World.cs:316`) imprime
**nueve métricas de tiempo** y **cinco campos estables**. Cada número, su unidad
y su umbral:

| # | Métrica | Unidad | Impreso en | Ventana / muestra | Umbral (techo) | Decide sin `--perfil` |
|---|---|---|---|---|---|---|
| 1 | `fisica` | µs/paso | `:388` | 20 000 pasos (`:334`) | 12,0 (`:561`) | no |
| 2 | `rieles` | µs/salto | `:388` | 2 000 saltos (`:359`) | 250,0 (`:562`) | no |
| 3 | `prediccion` | ms | `:388` | 20 predicciones (`:380`) | 12,0 (`:563`) | no |
| 4 | `fisica29` | µs/paso | `:416` | 1 000 pasos (`:397`) | 630,0 (`:564`) | no |
| 5 | `simple_descenso` | µs/paso | `:416` | 1 000 pasos (`:397`) | **sin techo** | no (sólo informa) |
| 6 | `mecanicas` | µs/paso | `:478` | 1 200 pasos (`:426`) | 320,0 (`:565`) | no |
| 7 | `rodadura` | µs/paso | `:478` | 2 000 pasos (`:453`) | 75,0 (`:566`) | no |
| 8 | `terreno` | µs/tramo | `:527` | 100 tramos (`:487`) | 330,0 (`:567`) | no |
| 9 | `consulta` | µs/altura | `:527` | 8 000 consultas (`:488`) | 0,36 (`:568`) | no |

Los ocho techos se combinan en `budgetOk` (`:608`). Ese presupuesto **sólo entra
en el código de salida cuando la escena recibe `--perfil`**
(`profileDecides = HasFlag("--perfil")`, `:629`; `ok = invariantOk && (budgetOk ||
!profileDecides)`, `:635`). Sin `--perfil`, una corrida dentro del presupuesto y
una fuera imprimen el mismo resultado en el código de salida: sólo cambia el
texto `presupuesto=ok|fuera` (`:641`).

### Qué es estable (digest) y qué depende de la máquina

**Estable — no depende de la máquina, decide siempre** (`digestOk`, `:596`;
`measuredOk`, `:621-627`):

- `cuerpos=40` (`:590`), `piezas=30/30` (`:590`), `pasos=5200/5200` (`:591`),
  `altura_media=1049.864` (`:592`), `cache=64/64`, `acierto=True` (`:593`).
- El digest FNV-1a de 32 bits de ese resumen (`StableDigest`, `:281-293`),
  contrastado con la constante `ExpectedSummaryDigest = "1713c240"` (`:273`).
- Las banderas de medición válida: `booster`, `globo`, `rueda`, `valida`,
  `cacheBounded` (`:621-627`).

**Depende de la máquina — sólo decide con `--perfil`**: las nueve métricas de
tiempo de la tabla. Son ventanas de 4 a 8 ms que una pausa del planificador o
del recolector infla sin que el código empeore (comentario en `:598-607`).

El `digest` no es una firma criptográfica; es un número corto para comparar dos
versiones byte a byte. Un valor distinto pone el código de salida en 1 siempre,
con o sin `--perfil`.

---

## 3. Herramientas disponibles y ausentes

**Disponibles (usadas en esta corrida):**

- Cronómetro de PowerShell: `[System.Diagnostics.Stopwatch]` alrededor de cada
  proceso (`dotnet build`, `dotnet test`, Godot).
- `dotnet test <csproj absoluto> --no-build` — no recompila, mide la suite.
- `dotnet build <slnx absoluto> -v q --nologo` — compila una vez, fuera de la
  ventana cronometrada de las escenas.
- Contadores del proceso por `Get-Process`: `CPU` (tiempo acumulado),
  `WorkingSet64`; y por `Get-CimInstance Win32_Process`.
- Estado de la máquina: `Win32_Processor.LoadPercentage`,
  `Win32_OperatingSystem.FreePhysicalMemory`.
- `Get-Process Godot*` para la guarda de exclusividad.
- El propio `--perf-test` mide µs/ms internos con `Stopwatch` sobre bucles
  acotados; es la única fuente de tiempos sub-milisegundo del proyecto.

**Ausentes (no hay que inventarlos):**

- **Profiler** de CPU o memoria (no hay `dotnet-trace`/`dotnet-counters`
  instalado ni perfilador de Godot configurado).
- **Contadores de GPU**: la GPU es integrada y el juego no expone ninguno.
- **Captura de FPS**: no existe. `grep` de `Fps|FPS|Engine.GetFramesPerSecond|
  Performance.` sobre `game/Scripts/*.cs` no devuelve coincidencias; la escena
  corre `--headless` y no mide fotogramas.
- Contadores de hardware (temperatura, frecuencia efectiva, energía).

Por eso este inventario mide **costo de simulación en µs/ms**, no fotogramas ni
uso de GPU.

---

## 4. Protocolo de medición y violaciones registradas

### Protocolo (lo que hace válido un número)

1. **Una escena por máquina.** Todos los worktrees comparten
   `%APPDATA%\Godot\app_userdata\Orbital Rocket Simulator`; dos escenas en
   paralelo se pisan `ajustes.json`, `partida.json`, `desafios.json` y
   `carrera.json` (`analisis/CONTRATO-HANDOFF.md:90-95`). Antes de lanzar:
   `Get-Process Godot*`; si hay uno ajeno vivo, **esperar**.
2. **Sin campañas en paralelo.** Nada de `verify.ps1` completo ni `cerrar.ps1`
   mientras se mide una escena o la suite.
3. **Medición en reposo.** El build y el arranque de `dotnet` van **fuera** de
   la ventana cronometrada de la escena. Una corrida de calentamiento descartada
   paga la importación inicial (la primera escena de un proyecto sin caché costó
   **1,86 s** contra **0,88 s** después; `analisis/TIEMPOS-TANDA.md:98-101`).
4. **Declarar el estado de carga.** Un número sin el estado de la máquina no
   vale (`TIEMPOS-TANDA.md:165-167`).

### Violaciones de ese protocolo ocurridas en la sesión

- **16 procesos ajenos en bucle de CPU** aparecieron a las 19:41:22 sobre los
  8 hilos lógicos, y toda cifra posterior quedó inflada **2× a 3×**
  (`analisis/TIEMPOS-TANDA.md:14-27`). Se excluyeron del informe.
- **19 procesos `dotnet` quemando CPU** en la segunda medición; se terminaron
  con autorización. `cerrar.ps1` midió **443,7 s** con carga contra **51,2 s**
  en reposo: **8,7 veces** (`TIEMPOS-TANDA.md:177-208`).
- **Dos escenas superpuestas** el 01/12/2026 borraron `partida.json` y
  `desafios.json` del jugador (`CONTRATO-HANDOFF.md:93-95`). Es la violación
  exacta de "una escena por vez".
- **Ventana de esta corrida, declarada:** las otras cuatro unidades estaban
  leyendo (4 procesos `opencode`, `chrome`, 2 nodos MSBuild inactivos en
  `nodemode:1`), `LoadPercentage=28`, RAM libre ~1,6–2,1 GB. **No es reposo
  puro**; los tiempos por debajo de ~1 s no son concluyentes y las métricas
  internas en µs se informan con esa reserva.

---

## 5. Baseline medida

Todo con ruta absoluta al `.csproj`/`.slnx`. Godot verificado ausente antes y
después. Build una sola vez, fuera de la ventana de las escenas.

### Compilación (precondición, una vez)

| Bloque | Comando | Reloj (s) | Salida literal |
|---|---|---|---|
| build | `dotnet build <repo>-worktrees\ors-pre19-m\Ors.slnx -v q --nologo` | **10,43** | `Compilación correcta.` / `1 Advertencia(s)` / `0 Errores` |

La advertencia es preexistente: `TelemetryTests.cs(232,9): warning xUnit2013`.

### Suite: tres corridas `--no-build`

| Corrida | Comando | Reloj (s) | Salida literal (última línea) |
|---|---|---|---|
| 1 | `dotnet test …\Ors.Core.Tests.csproj --no-build` | **6,24** | `Correctas! - Con error: 0, Superado: 1174, Omitido: 0, Total: 1174, Duración: 3 s` |
| 2 | idem | **3,87** | `… Superado: 1174 … Duración: 2 s` |
| 3 | idem | **4,40** | `… Superado: 1174 … Duración: 2 s` |

Dispersión: mínimo **3,87 s**, máximo **6,24 s**, media **4,84 s**, rango
**2,37 s**. La corrida 1 es la más lenta (arranque en frío de `dotnet`); las
corridas 2 y 3, ya calientes, caen en 3,9–4,4 s. **1174 pruebas, 0 errores, 0
omitidas** en las tres.

### Escena de perfil: una corrida `--perf-test`

Comando: `Godot_v4.7.2-stable_mono_win64_console.exe --headless --path game
--quit-after 200000 -- --perf-test`
Código de salida **0**, reloj de pared **1,61 s**, sin líneas `ERROR:` ni
`WARNING:`. Salida literal:

`text
PERFTEST fisica=1,1 us/paso rieles=53,6 us/salto prediccion=1,05 ms  cuerpos=40
PERFTEST fisica29=48,2 us/paso simple_descenso=26,4 us/paso piezas=30/30 valida=True pasos=1000/1000
PERFTEST mecanicas=25,9 us/paso rodadura=6,7 us/paso booster=True globo=True rueda=True pasos=1200/1200 rodadura_pasos=2000/2000
PERFTEST terreno=100 tramos (53,4 us/tramo) consulta=0,05 us/altura altura_media=1049,9 m cache=64/64 acierto=True
PERFTEST veredicto digest=ok presupuesto=ok perfil=no
PERFTEST resumen cuerpos=40 piezas=30/30 pasos=5200/5200 altura_media=1049.864 cache=64/64 acierto=True ok=True digest=1713c240
PERFTEST OK
`

Lectura contra los techos (§2):

| Métrica | Medido | Techo | Margen |
|---|---|---|---|
| `fisica` | 1,1 µs/paso | 12,0 | 10,9× |
| `rieles` | 53,6 µs/salto | 250,0 | 4,7× |
| `prediccion` | 1,05 ms | 12,0 | 11,4× |
| `fisica29` | 48,2 µs/paso | 630,0 | 13,1× |
| `mecanicas` | 25,9 µs/paso | 320,0 | 12,4× |
| `rodadura` | 6,7 µs/paso | 75,0 | 11,2× |
| `terreno` | 53,4 µs/tramo | 330,0 | 6,2× |
| `consulta` | 0,05 µs/altura | 0,36 | 7,2× |

El `digest=1713c240` coincide con `ExpectedSummaryDigest` (`:273`): el resumen
estable no derivó. **Una sola corrida de perfil en reposo parcial no permite
afirmar dispersión** de las métricas internas; la dispersión de la suite sí se
midió (arriba).

---

## 6. Qué le falta a C20

Con lo anterior, el inventario está completo para lo que el proyecto **hoy**
puede medir, pero faltan piezas para que C20 optimice con evidencia:

1. **Repeticiones en reposo puro** de `--perf-test` (tres corridas como mínimo,
   igual que la suite) para separar ruido de costo; hoy hay una sola.
2. **Medición de fotograma real**: no existe captura de FPS ni tiempo de cuadro
   con ventana; el perfil mide costo de simulación, no de render.
3. **Contadores de GPU y memoria del proceso** durante una escena con ventana
   (hoy sólo hay `WorkingSet64` puntual y una GPU integrada sin contadores).
4. **Un profiler** (CPU/memoria) para atribuir el costo a funciones; hoy el
   perfil sólo da totales por bucle.
5. **Cifras de las 16 escenas no medidas** en `TIEMPOS-TANDA.md:106-116`, que
   siguen pendientes de una ventana libre.
6. **Una garantía de exclusividad automática**: la guarda es manual
   (`Get-Process Godot*`); no hay bloqueo que impida dos escenas en paralelo, y
   ya se perdieron partidas por eso (`CONTRATO-HANDOFF.md:93-95`).

---

## Key Learnings

- El hardware real es modesto y de un solo perfil: **4 núcleos / 8 hilos, 11,65
  GB de RAM, GPU integrada**, sin VRAM dedicada; cualquier cifra de GPU es
  inviable en esta máquina.
- `--perf-test` separa limpio lo estable del digest (`1713c240`, decide
  siempre) de los ocho techos de tiempo (sólo deciden con `--perfil`); en la
  medición de hoy todo quedó entre 4,7× y 13,1× por debajo de su techo.
- La baseline es barata y estable: suite **1174 pruebas en 3,87–6,24 s** y
  escena de perfil **1,61 s**, pero la ventana no fue reposo puro (otras cuatro
  unidades leyendo, ~28 % de carga, ~1,9 GB de RAM libre): por debajo de ~1 s
  no es concluyente.
