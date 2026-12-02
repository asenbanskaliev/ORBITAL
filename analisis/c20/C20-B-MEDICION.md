# C20-B — Medición de rendimiento contra el objetivo fijado

Ítem 703. Tarea 15 del paquete `ORBITAL_C19_C24_V3_2`. Unidad de medición: no se
modifica código. Raíz: `<repo>` (sin worktree). Fecha: 02/12/2026.

**Criterio fijado antes de la primera corrida: 08:25 (hora local).**

Este documento se escribió en dos momentos y el lector puede verificarlo por el
orden de las secciones: **§1 a §3 se escribieron antes de ejecutar cualquier
escena**; **§4 en adelante se agregó después de las corridas** y no cambió nada
de §1 a §3.

---

## 1. Qué significan «baseline» y «candidato» en esta tarea

La tarea 15 del paquete (`%TEMP%\opencode\ORS-V3-2\ORBITAL_C19_C24_V3_2\plan\TAREAS.json`)
dice, textual y completo, sobre `C20-B`:

`json
{
  "id": "C20-B",
  "ciclo": "C20",
  "rol": "A2",
  "dependencias": ["C20-A"],
  "objetivo": "Medir baseline y candidato reproducibles",
  "recursos": ["HOST_MEDICION_EXCLUSIVA", "VENTANA"],
  "decisiones": ["plataformas", "hardware_objetivo", "presupuesto_rendimiento"],
  "evidencia": "CSV y entorno",
  "criterio": "Revisión independiente y evidencia conforme al protocolo.",
  "obligatoria": true
}
`

Eso es **todo** lo que la tarea define. Por lo tanto:

- **`baseline`**: la tarea **no lo define**. Su único sentido derivable del
  paquete es el que fija `C20-A` («Diseñar escenarios y baseline»), cuyo
  entregable en `analisis/c20/` es `C20-PROTOCOLO.md`; ese documento fija **cómo
  se mide** y declara que no califica nada. Tampoco nombra una entidad
  «baseline».
- **`candidato`**: **la tarea no lo define**. No hay en el paquete una versión
  anterior contra la cual comparar, ni un commit, ni un binario de referencia
  declarado. `analisis/DECISIONES-APROBADAS-02DIC.md:60` repite la fórmula
  («medir baseline y candidato») sin definir los términos.
- **No se inventa la comparación.** No hay par baseline/candidato en el
  repositorio, así que esta medición mide **el árbol actual como único sujeto**,
  y así queda escrito en el veredicto. Una comparación contra un sujeto que no
  existe sería una cifra sin fuente.

Lo que sí está definido por escrito, y se usa tal cual:

- El objetivo: **60 FPS**, fijado por el propietario en
  `analisis/DECISIONES-APROBADAS-02DIC.md:25` («`D-8` · 60 FPS como objetivo
  inicial · el número queda fijado antes de C20-B; si la medición no lo alcanza,
  se reporta el fallo, no se baja el objetivo»).
- El equipo objetivo: **i7-1165G7, 4/8, 11,65 GB, Iris Xe, Windows 11
  10.0.26200, `gl_compatibility`, 1280×720** (`analisis/PLAN-DECISIONES.md:401`,
  opción (b) aprobada).
- El presupuesto de fotograma: **`1000/60 = 16,67 ms`**
  (`analisis/PLAN-DECISIONES.md:131`), aritmética declarada, no medición.

---

## 2. Criterio de esta unidad, fijado antes de medir

Estos cinco puntos **no se tocan** después de la primera corrida. Si el resultado
es malo, se escribe malo.

| Punto | Valor fijado |
|---|---|
| **Sujeto** | El árbol actual de `<repo>` como único sujeto. Sin baseline/candidato: la tarea no los define (§1). |
| **Escenario** | El único escenario de rendimiento que el repositorio sabe correr: `--perf-test --perfil` en `--headless`, con tope `--quit-after 200000`. Sus nueve cargas acotadas son las que reporta el instrumento (§4.1). No se agrega ningún escenario. |
| **Métrica primaria** | **FPS medios** en la ventana de la corrida, sobre el equipo objetivo, con `gl_compatibility` y 1280×720. |
| **Otras métricas** | Las nueve del instrumento (§4.1), con **mediana** como número principal y **rango** obligatorio. Se reportan como diagnóstico declarado: **no sustituyen a la métrica primaria**. |
| **Corridas** | **1 de calentamiento descartada** + **5 medidas**, secuenciales, una ventana Godot por vez, `APPDATA` propio borrado en `finally`. |
| **Descarte de calentamiento** | Sólo la primera corrida (paga importación y arranque). Se registra su resultado, no entra a la estadística. Ninguna otra corrida se descarta por salir mal. |
| **Criterio de aprobación** | **Mediana de los FPS medios ≥ 60,0** y **ninguna de las 5 corridas por debajo de 60,0**. Un solo valor por debajo es **NO ALCANZA**. |
| **Si el instrumento no existe** | El veredicto de la métrica primaria es **`NO_MEDIDO`** con la causa exacta, y **no se sustituye por una magnitud distinta**. Una puerta no ejecutada no es un PASS. |

---

## 3. Estado de la máquina antes de la primera corrida

Tomado a las **08:25:11** del 02/12/2026, antes de compilar y antes de abrir
cualquier ventana Godot.

`text
Get-Process Godot*,dotnet,msbuild,dotnet*
  Id   ProcessName   CPU     WorkingSet64
  328  dotnet        1,12    103587840
  1400 dotnet        53,66   147132416
  1832 dotnet        50,83   149069824
  4756 dotnet        1,09    105472000
`

Procesos por nombre (los doce más numerosos):

`text
Count Name
   88 svchost
   16 chrome
   10 conhost
    6 msedgewebview2
    4 node
    4 WUDFHost
    4 dotnet
    3 RtkAudUService64
    2 WmiPrvSE
    2 taskhostw
    2 RuntimeBroker
    2 pwsh
`

**No hay ningún `Godot` ni `msbuild` vivo.** Los cuatro `dotnet` son:

`text
1400  "...\dotnet.exe" "...\sdk\10.0.301\MSBuild.dll" /nodeReuse:true /nodemode:1
1832  "...\dotnet.exe" "...\sdk\10.0.301\MSBuild.dll" /nodeReuse:true /nodemode:1
4468  "dotnet"...\pwsh.dll -NoLogo -NoProfile -NonInteractive -Command "Get-C...
17964 "dotnet"...\pwsh.dll -NoLogo -NoProfile -NonInteractive -Command "$a=@{...
`

Los dos `MSBuild.dll` son nodos de compilación en espera (`/nodeReuse:true`), no
compilaciones en curso; los dos `pwsh.dll` son las consultas de este mismo
informe. **No aparece el bucle `for($i=1;;$i++)`** que `C20-PROTOCOLO.md:266-277`
marca como señal de no medir.

Carga observada en la misma ventana, con delta de CPU medido sobre 6 s en todos
los procesos:

`text
delta de CPU total en 6 s: 1,01 s  (~0,17 de 8 hilos lógicos, ~2 %)
único proceso con delta > 0,3 s: opencode 0,34 s
Win32_Processor.LoadPercentage: 9   (y 4 en la muestra siguiente)
FreePhysicalMemory: 2,70 GB  (y 2,55 GB en la muestra siguiente)
`

Equipo:

`text
Name: 11th Gen Intel(R) Core(TM) i7-1165G7 @ 2.80GHz
NumberOfCores: 4
NumberOfLogicalProcessors: 8
Caption: Microsoft Windows 11 Home
Version: 10.0.26200
TotalVisibleMemorySize: 12216856 KB  (11,65 GiB)
GPU: Intel(R) Iris(R) Xe Graphics, driver 31.0.101.5186
GPU secundaria: AnyViewerIddDriver Device (virtual, sin VRAM declarada)
`

El equipo coincide con el objetivo declarado en `analisis/PLAN-DECISIONES.md:401`
(i7-1165G7, 4/8, 11,65 GB, Iris Xe, Windows 11 10.0.26200).

**Declaración de exclusividad, en los términos de `C20-PROTOCOLO.md:247-251`:**
la ventana se declara **limpia** porque no hay ningún `Godot` vivo, no hay
compilación ni campaña en paralelo, **ningún proceso ajeno está en bucle de
CPU** (delta total 1,01 s en 6 s), y la carga declarada no muestra una suba
sostenida. Quedan vivos, ociosos y declarados: 16 procesos `chrome`, 6
`msedgewebview2`, 4 `node` (el propio agente), 4 `dotnet` (2 nodos MSBuild en
espera y 2 consultas propias). Ninguno consumió CPU medible en la muestra. Si
alguno se activara durante la campaña, la ventana dejaría de ser limpia y el
resultado se publicaría como exploratorio.

---

## 4. Qué mide el instrumento y qué no

### 4.1 El escenario de `--perf-test`

`RunPerformanceTest` (`game/Scripts/SelfTest.World.cs:316`) **no abre una ventana
ni corre un bucle de fotogramas**. Construye una simulación del núcleo
(`Ors.Core`) y mide nueve cargas acotadas con `Stopwatch`: paso de física en
atmósfera (20 000 pasos), salto en rieles (2 000), predicción (20), nave del
catálogo y cohete de demostración en descenso (1 000 pasos cada uno), mecánicas
(1 200), rodadura (2 000), generación de 100 tramos y 8 000 consultas de altura.
Después imprime el resumen estable, calcula el digest y retorna un código
(`:316-647`). La corrida completa dura **0,85–0,89 s** (§5), que es el orden de
las nueve ventanas: no hay tiempo de juego.

Los ocho techos (`:561-568`) son constantes del código y su justificación está en
`:531-560`. `simple_descenso` no tiene techo y no entra en `budgetOk`
(`:608-615`).

### 4.2 Por qué la métrica primaria queda `NO_MEDIDO`

El criterio fijado en §2 pide **FPS medios** sobre el equipo objetivo. No se
miden, por estas tres causas verificables:

1. **El escenario no dibuja un solo fotograma.** Se lanza con `--headless`
   (`tools/verify.ps1:2503`; `C20-PROTOCOLO.md:384`), y la escena mide bucles
   del núcleo, no cuadros. Un FPS de un proceso headless no es FPS de
   renderizado.
2. **El repositorio no tiene captura de fotograma.** `grep` de
   `GetFramesPerSecond|FrameTime|frames_per_second|Engine.MaxFps|max_fps|max-fps`
   sobre todos los `*.cs` del repositorio (38 archivos en `game/Scripts` más
   `src/` y `tests/`) devuelve **0 coincidencias**; sobre `tools/*.ps1` no hay
   ninguna captura de FPS (sólo menciones de *framebuffer*, que es otra cosa).
   Esto coincide con lo que ya había registrado `C20-PROTOCOLO.md:134-142`.
3. **Derivar FPS del costo de simulación no es una medición.** El propio
   dossier lo dice: «no hay captura de fotograma … así que el número es
   producto, no medición» (`analisis/PLAN-DECISIONES.md:401`). Un FPS calculado
   a partir de µs/paso sería una cifra inventada, y este informe no la escribe.

**El binario del motor sí tiene `--print-fps`** (`Godot_v4.7.2-stable_mono_win64_console.exe
--help` → `--print-fps   Print the frames per second to the stdout.`). No se usó,
y no es una omisión: con `--headless` imprimiría la tasa del bucle sin
renderizado, y en una ventana el proyecto **no declara** ni
`display/window/vsync/vsync_mode` ni ningún límite de FPS (`game/project.godot`
sólo declara `renderer/rendering_method` y el color de fondo), de modo que
cualquier lectura en ventana partiría de los valores por defecto del motor y
tendría como techo la sincronización de la pantalla, no la capacidad del juego.
Además, ninguna escena del repositorio dibuja el juego de forma sostenida: la
familia con ventana (`--hud-test`) lee un framebuffer para una prueba de píxeles,
no muestrea tasas de cuadro. Un número así no responde la pregunta del criterio.

**Consecuencia:** la métrica primaria es `NO_MEDIDO`, y el objetivo de 60 FPS
**no queda alcanzado ni refutado** por esta unidad. Lo que sigue (§5–§7) es el
diagnóstico que el instrumento sí entrega.

---

## 5. La campaña

`text
ventana: inicio 08:27:27 fin 08:27:38 (06 corridas secuenciales, 1 ventana Godot por vez)
build: `pwsh -NoProfile -File tools/verify.ps1` -> exit 0; "[verde] verificacion COMPLETA en verde: build, suite y 28 verificaciones de escena."
dll: <repo>\game\.godot\mono\temp\bin\Debug\Ors.Game.dll
     LastWriteTime 02/12/2026 08:23:21
     sha256 441A1C7F8353C0B8D5B238CDFB77D686FF8E5F4BCE6A930653D30CFDDC114727
comando por corrida: Godot_v4.7.2-stable_mono_win64_console.exe --headless --path <repo>\game
                     --quit-after 200000 -- --perf-test --perfil
aislamiento: APPDATA propio por corrida (appdata-<etiqueta>), borrado en finally; una carpeta por corrida
calentamiento: descartado, codigo=0, reloj=0,89 s
corridas: N=5; codigos=0,0,0,0,0; veredictos=PERFTEST OK x5; perfil=si x5; presupuesto=ok x5
stderr de las 6 corridas: 0 bytes
carga: LoadPercentage antes por corrida = 2 / 9 / 7 / 13 / 3 / 7
       LoadPercentage al cerrar = 5
RAM libre: 2,54-2,55 GB antes; 2,53-2,55 GB después; 2,63 GB al cerrar
exclusividad al cerrar: Get-Process Godot* -> vacio
archivos del jugador: huella de %APPDATA%\Godot\app_userdata\Orbital Rocket Simulator
       identica antes y despues (mismos nombres, tamaños y fechas de 01/12 y 02/12 01:02)
`

La puerta de salud se corrió **antes** de la campaña y en verde: build + suite +
28 verificaciones de escena, `--perf-test` incluida con `codigo=0`. Su lectura de
`--perf-test` (sin `--perfil`) dio `rieles=143,5 us/salto`, `fisica=0,9`,
`presupuesto=ok`; ese dato es de la puerta, no de la campaña, y no entra a la
estadística.

---

## 6. Tabla por escenario

Escenario único: `--perf-test --perfil`. Las cinco corridas medidas, con mediana
y rango. El «margen» es mediana / techo del código.

| métrica | unidad | techo | mediana | mínimo | máximo | rango | margen vs techo | ¿bajo techo? | ¿alcanza 60 FPS? |
|---|---|---|---|---|---|---|---|---|---|
| `fisica` | µs/paso | 12,0 | **0,9** | 0,9 | 1,0 | 0,1 | 7,5 % | sí, 5/5 | no medible (§4.2) |
| `rieles` | µs/salto | 250,0 | **131,4** | 130,2 | 134,8 | 4,6 | 52,6 % | sí, 5/5 | no medible (§4.2) |
| `prediccion` | ms | 12,0 | **0,96** | 0,95 | 0,99 | 0,04 | 8,0 % | sí, 5/5 | no medible (§4.2) |
| `fisica29` | µs/paso | 630,0 | **41,3** | 39,6 | 41,6 | 2,0 | 6,6 % | sí, 5/5 | no medible (§4.2) |
| `simple_descenso` | µs/paso | sin techo | **17,6** | 17,0 | 17,9 | 0,9 | — | informativa | no medible (§4.2) |
| `mecanicas` | µs/paso | 320,0 | **22,1** | 20,6 | 23,1 | 2,5 | 6,9 % | sí, 5/5 | no medible (§4.2) |
| `rodadura` | µs/paso | 75,0 | **5,3** | 5,0 | 5,4 | 0,4 | 7,1 % | sí, 5/5 | no medible (§4.2) |
| `terreno` | µs/tramo | 330,0 | **42,2** | 39,7 | 42,6 | 2,9 | 12,8 % | sí, 5/5 | no medible (§4.2) |
| `consulta` | µs/altura | 0,36 | **0,04** | 0,03 | 0,04 | 0,01 | 11,1 % | sí, 5/5 | no medible (§4.2) |

Corridas crudas, por métrica y por corrida:

| métrica | c1 | c2 | c3 | c4 | c5 |
|---|---|---|---|---|---|
| `fisica` | 1,0 | 1,0 | 0,9 | 0,9 | 0,9 |
| `rieles` | 134,8 | 130,6 | 133,4 | 130,2 | 131,4 |
| `prediccion` | 0,99 | 0,95 | 0,96 | 0,97 | 0,96 |
| `fisica29` | 41,6 | 41,6 | 39,8 | 41,3 | 39,6 |
| `simple_descenso` | 17,9 | 17,9 | 17,2 | 17,6 | 17,0 |
| `mecanicas` | 22,3 | 23,1 | 21,9 | 22,1 | 20,6 |
| `rodadura` | 5,3 | 5,3 | 5,4 | 5,3 | 5,0 |
| `terreno` | 42,3 | 40,6 | 42,6 | 42,2 | 39,7 |
| `consulta` | 0,04 | 0,03 | 0,04 | 0,04 | 0,03 |

Observación para `C20-R`, sin calificar: `rieles` da **131,4 µs/salto** de
mediana y es estable (rango 4,6 µs). El comentario del código documenta lecturas
limpias de **26,8 / 30,3 / 35,6 µs/salto** el 29/11/2026
(`game/Scripts/SelfTest.World.cs:537-539`), y su techo de 250 sale de 3 × 78,9
medido con carga (`:541`). Es decir: la métrica está **cuatro a cinco veces por
encima** de la lectura limpia documentada, y aun así **dentro** de su techo. No
se califica: el instrumento dice lo que dice y el techo no está en la métrica
primaria. Queda anotado como el único valor del perfil que no se parece a su
precedente.

---

## 7. Literales del instrumento

Calentamiento (descartado, sólo se registra):

`text
===== calentamiento codigo=0 reloj=0,89s carga_antes=2 ram_antes=2,55GB ram_despues=2,54GB =====
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

PERFTEST fisica=1,0 us/paso rieles=132,6 us/salto prediccion=0,96 ms  cuerpos=40
PERFTEST fisica29=40,9 us/paso simple_descenso=17,4 us/paso piezas=30/30 valida=True pasos=1000/1000
PERFTEST mecanicas=22,2 us/paso rodadura=5,3 us/paso booster=True globo=True rueda=True pasos=1200/1200 rodadura_pasos=2000/2000
PERFTEST terreno=100 tramos (42,1 us/tramo) consulta=0,04 us/altura altura_media=1049,9 m cache=64/64 acierto=True
PERFTEST veredicto digest=ok presupuesto=ok perfil=si
PERFTEST resumen cuerpos=40 piezas=30/30 pasos=5200/5200 altura_media=1049.864 cache=64/64 acierto=True ok=True digest=1713c240
PERFTEST OK
`

Las cinco corridas medidas:

`text
===== corrida1 codigo=0 reloj=0,85s carga_antes=9 ram_antes=2,54GB ram_despues=2,53GB =====
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

PERFTEST fisica=1,0 us/paso rieles=134,8 us/salto prediccion=0,99 ms  cuerpos=40
PERFTEST fisica29=41,6 us/paso simple_descenso=17,9 us/paso piezas=30/30 valida=True pasos=1000/1000
PERFTEST mecanicas=22,3 us/paso rodadura=5,3 us/paso booster=True globo=True rueda=True pasos=1200/1200 rodadura_pasos=2000/2000
PERFTEST terreno=100 tramos (42,3 us/tramo) consulta=0,04 us/altura altura_media=1049,9 m cache=64/64 acierto=True
PERFTEST veredicto digest=ok presupuesto=ok perfil=si
PERFTEST resumen cuerpos=40 piezas=30/30 pasos=5200/5200 altura_media=1049.864 cache=64/64 acierto=True ok=True digest=1713c240
PERFTEST OK
===== corrida2 codigo=0 reloj=0,86s carga_antes=7 ram_antes=2,54GB ram_despues=2,53GB =====
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

PERFTEST fisica=1,0 us/paso rieles=130,6 us/salto prediccion=0,95 ms  cuerpos=40
PERFTEST fisica29=41,6 us/paso simple_descenso=17,9 us/paso piezas=30/30 valida=True pasos=1000/1000
PERFTEST mecanicas=23,1 us/paso rodadura=5,3 us/paso booster=True globo=True rueda=True pasos=1200/1200 rodadura_pasos=2000/2000
PERFTEST terreno=100 tramos (40,6 us/tramo) consulta=0,03 us/altura altura_media=1049,9 m cache=64/64 acierto=True
PERFTEST veredicto digest=ok presupuesto=ok perfil=si
PERFTEST resumen cuerpos=40 piezas=30/30 pasos=5200/5200 altura_media=1049.864 cache=64/64 acierto=True ok=True digest=1713c240
PERFTEST OK
===== corrida3 codigo=0 reloj=0,87s carga_antes=13 ram_antes=2,55GB ram_despues=2,55GB =====
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

PERFTEST fisica=0,9 us/paso rieles=133,4 us/salto prediccion=0,96 ms  cuerpos=40
PERFTEST fisica29=39,8 us/paso simple_descenso=17,2 us/paso piezas=30/30 valida=True pasos=1000/1000
PERFTEST mecanicas=21,9 us/paso rodadura=5,4 us/paso booster=True globo=True rueda=True pasos=1200/1200 rodadura_pasos=2000/2000
PERFTEST terreno=100 tramos (42,6 us/tramo) consulta=0,04 us/altura altura_media=1049,9 m cache=64/64 acierto=True
PERFTEST veredicto digest=ok presupuesto=ok perfil=si
PERFTEST resumen cuerpos=40 piezas=30/30 pasos=5200/5200 altura_media=1049.864 cache=64/64 acierto=True ok=True digest=1713c240
PERFTEST OK
===== corrida4 codigo=0 reloj=0,87s carga_antes=3 ram_antes=2,55GB ram_despues=2,55GB =====
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

PERFTEST fisica=0,9 us/paso rieles=130,2 us/salto prediccion=0,97 ms  cuerpos=40
PERFTEST fisica29=41,3 us/paso simple_descenso=17,6 us/paso piezas=30/30 valida=True pasos=1000/1000
PERFTEST mecanicas=22,1 us/paso rodadura=5,3 us/paso booster=True globo=True rueda=True pasos=1200/1200 rodadura_pasos=2000/2000
PERFTEST terreno=100 tramos (42,2 us/tramo) consulta=0,04 us/altura altura_media=1049,9 m cache=64/64 acierto=True
PERFTEST veredicto digest=ok presupuesto=ok perfil=si
PERFTEST resumen cuerpos=40 piezas=30/30 pasos=5200/5200 altura_media=1049.864 cache=64/64 acierto=True ok=True digest=1713c240
PERFTEST OK
===== corrida5 codigo=0 reloj=0,86s carga_antes=7 ram_antes=2,55GB ram_despues=2,54GB =====
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org

PERFTEST fisica=0,9 us/paso rieles=131,4 us/salto prediccion=0,96 ms  cuerpos=40
PERFTEST fisica29=39,6 us/paso simple_descenso=17,0 us/paso piezas=30/30 valida=True pasos=1000/1000
PERFTEST mecanicas=20,6 us/paso rodadura=5,0 us/paso booster=True globo=True rueda=True pasos=1200/1200 rodadura_pasos=2000/2000
PERFTEST terreno=100 tramos (39,7 us/tramo) consulta=0,03 us/altura altura_media=1049,9 m cache=64/64 acierto=True
PERFTEST veredicto digest=ok presupuesto=ok perfil=si
PERFTEST resumen cuerpos=40 piezas=30/30 pasos=5200/5200 altura_media=1049.864 cache=64/64 acierto=True ok=True digest=1713c240
PERFTEST OK
`

Invariantes, en las 6 corridas: `cuerpos=40`, `piezas=30/30`,
`pasos=1000/1000`, `pasos=1200/1200`, `rodadura_pasos=2000/2000`,
`pasos=5200/5200`, `altura_media=1049.864`, `cache=64/64`, `acierto=True`,
`valida=True`, `booster=True`, `globo=True`, `rueda=True`, `ok=True`,
`digest=1713c240`, `perfil=si`. **Ninguna corrida falló.** La dispersión es
chica: la amplitud mediana/máximo-mínimo de las nueve métricas está entre 3,5 %
(`rieles`) y 25 % (`consulta`, sobre 0,01 µs de resolución de impresión).

---

## 8. Veredicto contra los 60 FPS

| criterio fijado en §2 | resultado |
|---|---|
| Mediana de FPS medios ≥ 60,0 | **`NO_MEDIDO`**: no hay medición de FPS |
| Ninguna corrida por debajo de 60,0 | **`NO_MEDIDO`**: no hay medición de FPS |
| Veredicto del objetivo `D-8` (60 FPS) | **`NO_MEDIDO`** — ni alcanzado ni refutado |

**El objetivo de 60 FPS no se alcanza ni se deja de alcanzar en esta unidad,
porque no se midió.** No es un PASS: es una puerta que no se pudo ejecutar con
este instrumento, y así queda escrita. La causa exacta está en §4.2: el
escenario es headless, mide costo de simulación en µs/ms y no dibuja
fotogramas; el repositorio no tiene captura de FPS; y derivar FPS del costo de
simulación sería una cifra de producto, no de medición.

Lo único que sí se puede afirmar, con el literal del instrumento:

- El perfil de rendimiento del núcleo está **holgado**: las ocho métricas con
  techo quedan entre **6,6 % y 52,6 %** de su techo, con mediana y rango
  reportados y `presupuesto=ok` en las 6 corridas.
- El sujeto es **reproducible**: digest `1713c240` y los invariantes idénticos
  en 6 corridas consecutivas, stderr vacío, 0,85–0,89 s por corrida.
- Eso **no** demuestra que el juego sostenga 60 FPS: la simulación es una parte
  del fotograma y el renderizado, el HUD y el mundo dibujado no se midieron.

---

## 9. Lo que no se pudo medir y su causa

| qué | causa exacta |
|---|---|
| **FPS medios, P1 o percentil de cuadro** | No hay captura de fotograma: 0 coincidencias de `GetFramesPerSecond|FrameTime|frames_per_second|Engine.MaxFps|max_fps|max-fps` en todo el código; `--perf-test` corre `--headless` y no dibuja. `--print-fps` del motor no sirve como medición por las razones de §4.2. |
| **Comparación baseline / candidato** | La tarea 15 no define ninguno de los dos términos (§1) y no hay versión de referencia en el repositorio. No se inventa el par. |
| **Tiempo de fotograma del mundo dibujado** | Sólo existe instrumento para el núcleo (`Ors.Core`); `WorldRenderer.cs` y el HUD no tienen medición de costo ni de cuadro. |
| **Uso de GPU / VRAM** | GPU integrada (Iris Xe, 128 MB declarados) y el juego no expone contadores; el motor no los imprime. |
| **Atribución de costo por función** | No hay profiler instalado ni configurado (`C20-PROTOCOLO.md:125-139`). |
| **Comportamiento con carga ajena** | Se midió en ventana limpia, que es la condición del protocolo; con carga el número es exploratorio y no se buscó. |

---

## 10. Superficie y artefactos

- **Escrito en el repositorio: sólo este archivo** (`git status --short` →
  `?? analisis/c20/C20-B-MEDICION.md`). No se tocó código, ni `tools/`, ni
  `TODO.md`, ni ningún otro informe.
- Artefactos fuera del repositorio:
  `%LOCALAPPDATA%\Temp\opencode\c20b-medicion-20261202-0830\`
  (12 archivos: los seis `*.out.txt` y los seis `*.err.txt`) y el script
  `%LOCALAPPDATA%\Temp\opencode\c20b-campana.ps1`.
- `tools/verify.ps1` dejó su propio registro en
  `analisis/ejecuciones/20261202T072612Z-8a27fb78` (gitignoreado, artefacto del
  arnés, no de esta unidad).

---

## Key Learnings

- La tarea 15 pide «baseline y candidato» y **no define ninguno de los dos**: la
  única medición honesta es el árbol actual como sujeto único. Definir el par a
  posteriori habría sido inventar la comparación.
- **Un objetivo de 60 FPS sin instrumento de fotograma no se puede aprobar ni
  reprobar**: queda `NO_MEDIDO`. Escribir un FPS derivado de µs/paso habría
  producido un PASS falso; el propio dossier ya lo advertía
  (`PLAN-DECISIONES.md:401`).
- La puerta en verde y el perfil holgado (6,6 %–52,6 % de los techos) **no son**
  un veredicto de 60 FPS: miden una parte del fotograma, no el fotograma.
- `rieles` a 131,4 µs/salto está dentro de su techo de 250 pero cuatro a cinco
  veces por encima de la lectura limpia documentada (26,8–35,6): es el único
  número del perfil que no se parece a su precedente y merece mirada en `C20-R`.
- La ventana se sostuvo limpia y declarada: 4 `dotnet` (2 nodos MSBuild en
  espera, 2 consultas propias), 16 `chrome` y 4 `node` ociosos con 1,01 s de CPU
  total en 6 s; ninguna corrida llegó a 0,9 s y stderr quedó vacío en las seis.

---

## 11. Segunda pasada del ítem 729: NO_MEDIDO

**02/12/2026, 12:44 hora local.** No se lanzó ninguna corrida de FPS: la
condición previa exige que el instrumento cubra los escenarios fijados y no se
pudo acreditar. Esta sección agrega evidencia a la campaña histórica anterior;
las afirmaciones de ausencia del instrumento en §§4 y 9 describen aquella
campaña, no el código actual.

- `C20-PROTOCOLO.md:120-124` exige en `flota` tres naves de 30 piezas.
  `game/Scripts/SelfTest.Fps.cs:237-253` añade dos naves construidas con
  `BuildRepresentativeCatalogVessel`, pero no sustituye ni verifica la nave
  inicial por una de 30 piezas. Por tanto el escenario exigido no queda
  acreditado por el instrumento.
- `C20-PROTOCOLO.md:135-137` exige prueba de VSync efectivamente desactivado.
  `SelfTest.Fps.cs:138-141,169-174` solicita desactivarlo y publica la solicitud,
  sin publicar una comprobación posterior de su estado efectivo. No se dispone
  aquí de esa prueba.
- Los siete escenarios `vuelo`, `lanzamiento`, `mapa`, `warp`, `flota`, `menu`
  y `editor` quedan **NO_MEDIDO** en esta segunda pasada: cero calentamientos y
  cero corridas medidas. No hay mediana ni veredicto de cumplimiento de 60 FPS.
  El criterio previo permanece: mediana de FPS medios ≥ 60 y ninguna de las
  cinco corridas por debajo de 60, con una corrida de calentamiento descartada
  por escenario y los dos segundos internos descartados.

### Comprobaciones previas observadas

`text
2026-12-02T12:44:02.3157654+01:00
git status --short
 M TODO.md
 M analisis/COLA-UNIDADES.md
 M analisis/c20/C20-PROTOCOLO.md
 M game/Scripts/SelfTest.Fps.cs
 M game/Scripts/SelfTest.Save.cs
 M game/Scripts/SelfTest.cs
?? analisis/c24/C24-A-HASHES-PRIMERO.sha256
?? analisis/c24/C24-A-HASHES-SEGUNDO.sha256
?? analisis/c24/C24-A-INVENTARIO.md
?? game/THIRD-PARTY-NOTICES.txt

query session
query: The term 'query' is not recognized as a name of a cmdlet, function, script file, or executable program.

2026-12-02T12:44:20.2008337+01:00
& "$env:SystemRoot\System32\qwinsta.exe"
The term 'C:\WINDOWS\System32\qwinsta.exe' is not recognized as a name of a cmdlet, function, script file, or executable program.

Get-Process Godot* -ErrorAction SilentlyContinue
<sin resultados>
Get-CimInstance Win32_Processor | Select-Object LoadPercentage
LoadPercentage: 5
Get-CimInstance Win32_OperatingSystem | Select-Object FreePhysicalMemory
FreePhysicalMemory: 3117268
Get-Process | Where-Object { $_.MainWindowTitle } | Select-Object Id,ProcessName,SessionId,MainWindowTitle
20344 ApplicationFrameHost 1 Configuraci�n
 7672 chrome               1 Analizar v�deo de YouTube - Google Chrome
11340 SystemSettings       1 Configuraci�n
15800 TextInputHost        1 Experiencia de entrada de Windows
20140 WindowsTerminal      1 OC | Tareas prioritarias C20-C24
`

La enumeración de sesiones falló; los procesos con ventana pertenecen a la
sesión 1, pero esto no acredita que no haya otras sesiones. La inspección de
procesos `dotnet` mostró dos procesos MSBuild y la consulta propia, sin
establecer por sí sola si los primeros estaban activos. No se declara ventana
limpia. No se creó scratch porque no se ejecutó el juego; no se modificaron
fuentes ni el protocolo. Para continuar hace falta acreditar la configuración
de `flota`, la desactivación efectiva de VSync y la exclusividad de la sesión.

---

## 12. Mediciones posteriores con ventana: evidencia parcial

Las siguientes corridas son posteriores a §11 y no modifican sus conclusiones
históricas. Cinco escenarios completaron la campaña principal; `menu` quedó
interrumpido y `editor` se midió en una campaña separada. **No hay PASS global**,
ni comparación baseline/candidato, ni diagnóstico causal cerrado.

Fuente principal: `%LOCALAPPDATA%\Temp\opencode\c20b-kxQzoZ\logs\campaign.txt`
y archivos individuales del mismo directorio. El registro comienza a las
13:07:38 y termina a las 13:16:06 del 02/12/2026. Godot 4.7.2 informa
`OpenGL API 3.3.0 - Build 31.0.101.5186 - Compatibility - Using Device: Intel - Intel(R) Iris(R) Xe Graphics`.
La DLL de esa campaña figura con SHA-256
`9E5A7F862FF87BDD24026CFFC551056980C7F5263BD2C120043F79415F2A82A`
al inicio y al final. Los hashes de DLL entre campañas son diferentes: no se
atribuye a editor la misma compilación ni se equiparan los sujetos. Los archivos
indicados aquí no registran un hash de editor que permita citarlo.

Cada escenario completo tiene calentamiento `0` descartado y corridas `1–5`.
La tabla transcribe `fps_medios`; la mediana usa exclusivamente las cinco
corridas medidas. El instrumento informa ventana objetivo de 10 s y
calentamiento interno de 2 s. Los valores corresponden a escenarios
instrumentados, no a una garantía de toda partida.

| Escenario | FPS medios, corridas 1–5 | Mediana | Mínimo de `fps_minimo` en las cinco |
|---|---|---:|---:|
| vuelo | 217.000; 216.501; 213.181; 216.959; 215.758 | 216.501 | 59.766 |
| lanzamiento | 174.812; 175.074; 172.779; 174.309; 175.498 | 174.812 | 80.782 |
| mapa | 1023.888; 999.574; 1011.890; 1008.514; 1008.028 | 1008.514 | 81.340 |
| warp | 856.187; 862.347; 863.992; 845.343; 839.334 | 856.187 | 82.399 |
| flota | 333.371; 328.824; 331.229; 336.039; 332.304 | 332.304 | 94.949 |
| editor, campaña separada | 549.509; 543.741; 550.837; 538.479; 495.635 | 543.741 | 56.542 |

En esos seis conjuntos todas las medias observadas superan 60 FPS; esto no
significa que cada cuadro lo haga. El peor cuadro expresado como `fps_minimo`
queda por debajo de 60 en `vuelo-1` y `editor` corrida 5, mientras los mínimos
de los otros cuatro conjuntos completos quedan por encima. No se descartan esas
lecturas adversas ni se confunde `fps_minimo` con la media de una corrida.
El percentil publicado es `fps_p99`, no la duración bruta del peor cuadro.

La comprobación de VSync publicada por el instrumento, al inicio y al final de
la ventana, es `vsync_consultado=disabled vsync_consultado_fin=disabled`; en
las líneas también figura `vsync_antes=enabled vsync_solicitado=disabled`.
Es una consulta informada por el instrumento, no una medición independiente de
la presentación física. En flota se registran
`piezas_flota_inicio=30,30,30 piezas_flota_fin=30,30,30`.

### Interrupción y evidencia literal

`menu` tuvo calentamiento y tres corridas medidas completas; la cuarta imprimió
un resultado pero el proceso falló. No se inició `menu-5` ni `editor` en esa
campaña. No corresponde calcular una mediana de cinco ni declarar cumplimiento
de `menu`. Evidencia literal de `campaign.txt`:

`text
END=menu-4 EXIT=-1073741819 WALL=13.1461413
FPSTEST escenario=menu fps_medios=1590.644 fps_minimo=115.035 fps_p99=728.863 percentil=99 ventana_s=10.000 cuadros=15907 ventana_objetivo_s=10.000 calentamiento_s=2.000 pantalla=1280x720 vsync_antes=enabled vsync_solicitado=disabled vsync_consultado=disabled vsync_consultado_fin=disabled ok=True
STOP=Corrida fallida menu-4
`

Las medias de `menu-1` a `menu-3` fueron 1623.958, 1575.110 y 1642.496;
`menu-4.err.txt` está vacío. El `ok=True` impreso no anula el código de salida.
En varias corridas también aparece en stderr
`WARNING: 2 ObjectDB instances were leaked at exit (run with \`--verbose\` for details).`
No se ha establecido la causa de la salida ni su relación con ese aviso.

La fuente separada de editor es
`%LOCALAPPDATA%\Temp\opencode\c20-editor-4znZtn\`:
`warmup.stdout.txt` registra 563.511 FPS medios, descartados;
`run1.stdout.txt` a `run5.stdout.txt` contienen las cinco lecturas de la tabla.
Por ejemplo, `run5.stdout.txt` dice:

`text
FPSTEST escenario=editor fps_medios=495.635 fps_minimo=56.542 fps_p99=337.496 percentil=99 ventana_s=10.001 cuadros=4957 ventana_objetivo_s=10.000 calentamiento_s=2.000 pantalla=1280x720 vsync_antes=enabled vsync_solicitado=disabled vsync_consultado=disabled vsync_consultado_fin=disabled ok=True
`

Los archivos de salida de editor muestran las métricas, pero no acreditan por
sí solos los códigos de salida ni la exclusividad de la sesión. La campaña
principal comprueba procesos durante las corridas, pero esa comprobación no
demuestra ausencia de toda interferencia ni resuelve la limitación de sesiones
de §11. Los logs citados son artefactos temporales externos y deben conservarse
para revisión; esta adición no ejecutó mediciones.
