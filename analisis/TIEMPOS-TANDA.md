# TIEMPOS-TANDA.md — dónde se va el tiempo de una tanda

Medición del 29/11/2026, unidad 334 (regla 10: medir antes de optimizar).

Esta unidad **sólo mide**. No cambia código, no cambia escenas y no propone
optimizaciones: los números están para que quien optimice sepa qué es ruido y
qué no lo es.

Worktree: `<repo>-worktrees\ors-tiempos-tanda`.

## Advertencia de entorno: por qué faltan cifras

La medición válida ocupa una ventana de reposo que empieza con el primer build
y termina a las **19:41:22**. En ese instante aparecieron en la misma máquina
16 procesos ajenos en bucle infinito de CPU:

`text
"dotnet"...\pwsh.dll -NoProfile -Command $x=0.0; for($i=1;;$i++){ $x += [math]::Sqrt($i) }
`

junto con un `tools/verify.ps1` y un `tools/integrar.ps1` de otra ejecución.
El resultado fue **carga 100 % sobre 8 núcleos lógicos** sostenida. Los 16
procesos son ajenos y no se tocaron.

Consecuencia: toda cifra tomada después de las 19:41:22 quedó inflada entre 2x
y 3x y **no se informa como medición**. Lo medido en reposo es lo único que hay
en las tablas de este documento.

## Método

- Compilación una sola vez antes de las escenas y **fuera** del tiempo de cada
  escena: `dotnet build Ors.slnx -v q --nologo`.
- Build declarado como **limpio** porque el árbol no tenía `bin/` ni `obj/`
  antes de esa corrida (verificado con `Get-ChildItem -Directory -Recurse
  -Filter bin`: cero resultados).
- Escenas una por una, nunca `tools/verify.ps1` completo, con el binario de
  consola de Godot 4.7.2 mono:
  `%LOCALAPPDATA%\Programs\Godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe`
  - `--editor-test`: `--headless --path game res://Scenes/Editor.tscn -- --editor-test`
  - resto: `--headless --path game --quit-after 200000 -- <bandera>`
- `game/.godot` no tenía caché de importación, así que la primera corrida paga
  la importación del proyecto. Se hizo una **corrida de calentamiento
  descartada** (`--autotest`, 1,86 s) para que las escenas medidas no cargaran
  ese costo único.
- Reloj de pared con `System.Diagnostics.Stopwatch` alrededor de cada proceso.

## Lo medido en reposo

### Bloques

| Bloque | Comando | Reloj (s) | Salida literal |
|---|---|---|---|
| suite | `dotnet test` | **8,69** | `Correctas! - Con error: 0, Superado: 713, Omitido: 0, Total: 713, Duración: 1 s - Ors.Core.Tests.dll (net8.0)` |
| build (limpio) | `dotnet build Ors.slnx -v q --nologo` | **7,93** | `Compilación correcta.` / `0 Advertencia(s)` / `0 Errores` / `Tiempo transcurrido 00:00:07.00` |

Código de salida de los dos: 0.

De los 8,69 s de la suite, **1 s son las 713 pruebas**; los otros 7,69 s son
arranque de `dotnet`/MSBuild y comprobación del build. Es aritmética sobre las
dos cifras observadas, no una estimación.

### Escenas medidas (6 de 22)

Las seis terminaron antes de las 19:41:22. Todas con código 0, **cero** líneas
`ERROR:` y **cero** fugas (`were leaked`).

| Escena | Reloj (s) | Última línea literal |
|---|---|---|
| `--autotest` | **0,88** | `AUTOTEST OK` |
| `--band-test` | **0,76** | `BANDTEST OK` |
| `--moon-test` | **0,60** | `MOONTEST OK` |
| `--node-test` | **0,52** | `NODETEST OK` |
| `--menu-test` | **0,50** | `MENUTEST OK` |
| `--burn-test` | **0,50** | `BURNTEST OK` |
| **suma** | **3,76** | |

Ninguna de las seis es una repetición: cada una se midió una vez.

### Subtotal de lo válido

No es el total de la tanda: es lo único con cifra confiable.

| Bloque | Reloj (s) | Fracción del subtotal |
|---|---|---|
| suite | 8,69 | 42,6 % |
| build (limpio) | 7,93 | 38,9 % |
| 6 escenas | 3,76 | 18,5 % |
| **subtotal** | **20,38** | 100 % |

## Variación medida

**No hay variación válida de las tres escenas más lentas.** Las tres
repeticiones se hicieron entre las 19:42:08 y las 19:42:19, es decir **después**
de las 19:41:22, con la máquina saturada. Se excluyen; sus cifras
(`--system-test` 1,36 s, `--perf-test` 2,07 s, `--design-test` 1,49 s) no
describen el costo de la escena y no prueban nada sobre el ruido.

La única variación observada en reposo es **fría contra caliente** y es de otra
naturaleza: la misma bandera `--autotest` costó **1,86 s** en la primera
corrida del proyecto (sin caché de importación) y **0,88 s** en la siguiente.
La diferencia es de **0,98 s** y pertenece al arranque, no a la escena.

Sin repeticiones en reposo no se puede afirmar cuánto vale el ruido de una
escena. Queda como pendiente.

## No medido

### Escenas (16 de 22)

No medidas porque se corrieron a partir de las 19:41:22, con la máquina al
100 %:

`--transfer-test`, `--system-test`, `--design-test`, `--perf-test`,
`--abort-test`, `--eva-test`, `--mixed-test`, `--hud-test`, `--revert-test`,
`--teleport-test`, `--base-test`, `--save-test`, `--fleet-test`, `--mar-test`,
`--career-test`, `--editor-test`.

### Cierre

`pwsh tools/cerrar.ps1 -SinEscenas` **no tiene cifra confiable**: se corrió dos
veces con la máquina saturada y dio 212,42 s y 216,07 s. Esas cifras no se usan
como medición. El script terminó con código 0 las dos veces y su resumen fue
`casos=713 suites=99 escenas=22 documentos tocados=11`.

Subcomandos del cierre medidos también bajo carga y por el mismo motivo **no
usables**: `dotnet build` incremental 30,11 s, `dotnet test --no-build` 14,28 s,
`dotnet test --list-tests` 39,03 s. Sirven sólo como evidencia del factor de
inflación.

### Efecto secundario registrado

`cerrar.ps1 -SinEscenas` reescribe documentos con las cifras del runner: en
este árbol tocó 12 archivos (`PRUEBAS.md`, `ESTADO.md`, `README.md`, `PLAN.md`,
`ARQUITECTURA.md`,
`analisis/DISENO-BASES.md`, `analisis/PROCEDENCIA.md`,
`analisis/AUDITORIAS-POR-MUTACION.md`). Se respaldaron antes y se restauraron
por hash SHA256: 77 de 77 documentos quedaron idénticos a como estaban. Se
anota porque volverá a pasar en cada corrida mientras las cifras declaradas no
sean las del runner.

## Hallazgo

**El trabajo del proyecto es barato.** El build limpio cuesta unos 8 s y las
713 pruebas se ejecutan en 1 s. Sumando las seis escenas medidas, el costo
visible del proyecto va de medio segundo a menos de 1 s por escena.

**Lo caro parece el cierre, y no hay cifra confiable.** Es lo único del ciclo
que en las dos corridas superó los 200 s de reloj, contra 20 s de todo lo demás
medido en reposo. La magnitud está contaminada; el orden de magnitud no.

## Pendiente

Rehacer la medición completa cuando la máquina esté en reposo: las 16 escenas
faltantes, `cerrar.ps1 -SinEscenas` y una repetición de las tres más lentas
para separar ruido de costo.

## Key Learnings

- El núcleo es barato: 7,93 s de build limpio y 713 pruebas en 1 s de ejecución
  real, con 7,69 s de arranque de `dotnet` alrededor.
- Seis escenas de Godot costaron entre 0,50 s y 0,88 s en reposo: cualquier
  diferencia por debajo de ~1 s no es concluyente, porque el arranque del
  proyecto solo ya costó 0,98 s.
- Una medición de tiempos sin declarar el estado de carga de la máquina no vale
  nada: 16 procesos ajenos inflaron el cierre hasta cifras que parecen buenas y
  no lo son.

---

## Segunda medición: 30/11/2026, en reposo (ítem 337)

La primera medición quedó cortada por carga ajena. Esta se tomó con la máquina
**liberada**, después de que el propietario autorizara terminar los procesos que
la saturaban.

**Qué se encontró y qué se hizo.** A las 04:4x había **19 procesos dotnet
quemando CPU** con la misma forma que documenta la sección anterior
(`dotnet pwsh.dll -Command =0.0; for(=1;;++)`), más dos nodos de MSBuild.
Se terminaron **solo los 19 del bucle**, con autorización explícita del
propietario; no se tocó ningún nodo de MSBuild ni proceso de otra tanda con
trabajo en curso. La carga pasó de **100 %** a **12 %** y los dotnet de 21 a 3.

**Estado del árbol al medir:** master limpio, sin worktrees, sin otra corrida
del orquestador.

### Bloques

| Bloque | Comando | Reloj (s) |
|---|---|---:|
| build (incremental) | `dotnet build Ors.slnx -v q --nologo` | **1,40** |
| suite | `dotnet test --no-build` | **2,92** |
| puerta completa | `pwsh tools/verify.ps1` | **23,7** |
| cierre de tanda | `pwsh tools/cerrar.ps1` | **51,2** |

La puerta incluye build, suite y **24 verificaciones de escena**; el cierre
incluye lo mismo más la regeneración de los once documentos.

### El dato que faltaba

| Momento | `cerrar.ps1` |
|---|---:|
| con 19 quemadores ajenos (04:3x) | **443,7 s** |
| en reposo (04:5x) | **51,2 s** |

**8,7 veces.** Cualquier cifra tomada con la máquina cargada describe la carga,
no el proyecto: eso es lo que el ítem 337 tenía que dejar medido, y ahora está
medido en las dos condiciones.

Las cifras de la sección anterior (713 pruebas) son de su fecha; hoy la suite
tiene **751 pruebas en 103 suites**, y el build y la suite siguen siendo
baratos: **4,3 s entre los dos**.
