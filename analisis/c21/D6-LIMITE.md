# D6 · Límite de tamaño de archivo

Unidad de **medición**. Fija el número con datos representativos y deja en manos
del propietario qué hacer cuando un archivo lo supera (rechazo, aviso o nada).

## Método y entorno

- Se midieron los archivos reales del jugador en
  `%APPDATA%\Godot\app_userdata\Orbital Rocket Simulator`. **No se modificó
  ninguno**: se copiaron a `%TEMP%\opencode\d6-limite\real` y se midió la copia.
- Los archivos sintéticos, el arnés y la DLL compilada viven en
  `%TEMP%\opencode\d6-limite\`. No se tocó `src/`, `game/`, `tests/`, `tools/`
  ni otro informe. La compilación se hizo sobre una **copia** de `src/Ors.Core`
  en `%TEMP%` (misma DLL de 449 536 B que el árbol principal), no sobre el
  worktree.
- El arnés usa los serializadores de producción (`CareerState.ToJson`,
  `CareerUpgrades.ToJson`, `VesselDesignStore.ToJson`,
  `KeyBindingsStore.ToJson`, `GameSettingsStore.ToJson`) y los lectores de
  producción (`FleetSaveService.LoadFile` y `SaveGameService.LoadFile`, ambos
  por `PlayerFile.Read`).
- Entorno: `Microsoft Windows NT 10.0.26200.0`, x64, `dotnet` 8.0.11,
  RAM física **11,65 GB**.
- Cada cifra de lectura se tomó en un **proceso nuevo**; la memoria es
  `GC.GetTotalAllocatedBytes(precise)` y `PeakWorkingSet64`.

## 1. Tamaño real de los archivos del jugador

| archivo | bytes | `.bak` | contenido observado |
| --- | ---: | ---: | --- |
| `partida.json` | 5794 | ausente | 3 naves; 3 piezas + 1 tripulante por nave |
| `carrera.json` | 194 | ausente | `Funds=1398`, 5 piezas, 1 misión |
| `desafios.json` | 660 | ausente | 3 desafíos (2 + 2 + 4 pasos) |
| `sistema.json` | 21841 | 21841 | 40 cuerpos |
| `ajustes.json` | 265 | 265 | fijo |
| `teclas.json` | ausente | — | 740 B cuando se escribe (30 acciones) |
| `diseno.json` | ausente | — | 3240 B con 29 piezas |
| `mejoras.json` | ausente | — | 189 B con las 6 mejoras |
| `piezas.json` | ausente | — | sin ruta viva (D8); no es archivo del jugador |

`teclas.json` solo se escribe cuando el jugador reasigna una tecla
(`KeyBindingsStore.Save`); `diseno.json` cuando guarda un plano en el editor
(`Editor.cs:358,672,1344,1775`); `mejoras.json` cuando compra una mejora
(`Main.cs:807`, `Editor.cs:2178`). La ausencia es un hecho medido, no un
tamaño cero: el serializador de producción da el tamaño que tendrían.

`piezas.json` **no es un archivo del jugador en esta compilación**:
`PartLibraryFile.LoadFile` existe (`PartLibraryFile.cs:255`) pero ningún
llamador de producción lo usa (`C21-MATRIZ.md:52`; `grep PartLibraryLoader` en
`game/` = 0). `PLAN-DECISIONES.md` (D8) lo trata como formato de intercambio
sin ruta viva.

Los `.bak` observados son los de `sistema.json` y `ajustes.json`, que pasan por
`PlayerFile.Write`; carrera, desafíos y mejoras se escriben con escritura
directa y no generan respaldo. `partida.json` también usa `PlayerFile.Write`
(`FleetSaveService.Save`), pero en este árbol no tiene `.bak`: es el estado
observado, no una regla.

## 2. Crecimiento con el uso

Se generaron archivos sintéticos clonando los nodos del archivo real (misma
forma byte a byte) o llamando al serializador de producción, y se midió el
tamaño. El ajuste es lineal en todos los casos.

### 2.1 `partida.json` · naves

| naves | bytes | B/nave (marginal) |
| ---: | ---: | ---: |
| 1 | 1995 | — |
| 3 | 5795 | 1900 |
| 10 | 19096 | 1900 |
| 25 | 47611 | 1901 |
| 50 | 95124 | 1900 |
| 100 | 190156 | 1900 |
| 250 | 475296 | 1900 |
| 500 | 950490 | 1900 |
| 1000 | 1900152 | 1899 |

**1 900 B por nave** de 3 piezas + 1 tripulante; base ≈ 95 B. El archivo real
de 3 naves pesa 5794 B; el clon sintético da 5795 B (1 B de diferencia por los
dígitos de las posiciones).

### 2.2 `partida.json` · piezas y tripulación

| piezas (1 nave, sin tripulación) | bytes | B/pieza (marginal) |
| ---: | ---: | ---: |
| 1 | 994 | — |
| 3 | 1748 | 377 |
| 5 | 2502 | 377 |
| 10 | 4387 | 377 |
| 20 | 8167 | 378 |
| 29 | 11569 | 378 |

**≈ 378 B por pieza**; base ≈ 616 B. Una nave completa de 29 piezas ocupa
11 569 B.

| tripulantes (1 nave, 3 piezas) | bytes | B/tripulante (marginal) |
| ---: | ---: | ---: |
| 0 | 1789 | — |
| 1 | 1995 | 206 |
| 2 | 2192 | 197 |
| 4 | 2586 | 197 |
| 8 | 3374 | 197 |

**≈ 198 B por tripulante** (pendiente 0 → 8).

### 2.3 `partida.json` · flota de naves completas

| naves de 29 piezas + 1 tripulante | bytes | B/nave (marginal) |
| ---: | ---: | ---: |
| 10 | 116896 | — |
| 25 | 292111 | 11 681 |
| 50 | 584136 | 11 681 |
| 100 | 1168187 | 11 681 |

**≈ 11 681 B por nave completa**. Es el peor caso realista de la flota viva.

### 2.4 `desafios.json`

| entradas de 4 pasos | bytes | B/entrada (marginal) |
| ---: | ---: | ---: |
| 1 | 286 | — |
| 3 | 770 | 242 |
| 10 | 2465 | 242 |
| 50 | 12185 | 243 |
| 200 | 48736 | 244 |
| 1000 | 243937 | 244 |

**≈ 244 B por entrada** de 4 pasos; **≈ 20 B por paso** (medido aparte: 174 B
con 0 pasos, 295 B con 6). El archivo real de 3 desafíos pesa 660 B (220 B por
entrada, porque sus pasos tienen nombres más cortos que el caso sintético).

### 2.5 `carrera.json`, `mejoras.json` y `diseno.json`

| archivo | unidad | rango medido | B/unidad (marginal) | tamaño realista |
| --- | --- | --- | ---: | ---: |
| `carrera.json` | pieza desbloqueada | 0 → 30 piezas: 90 → 721 B | ≈ 21 | 721 B (30 piezas) |
| `mejoras.json` | mejora comprada | 0 → 6: 48 → 189 B | ≈ 24 | 189 B (6 mejoras) |
| `diseno.json` | pieza del plano | 1 → 100: 169 → 11 050 B | ≈ 110 | 3240 B (29 piezas) |

El archivo real de 5 piezas pesa 194 B; el sintético de 5 piezas (otros ids y
25 misiones) da 185 B. El crecimiento de `carrera.json` está **acotado por el
catálogo** (30 piezas); el de `mejoras.json`, por el árbol (6 mejoras); el de
`diseno.json`, por el plano que el jugador construya (29 piezas del catálogo,
50-100 si repite piezas).

### 2.6 `sistema.json`, `teclas.json` y `ajustes.json`

| archivo | unidad | rango medido | B/unidad (marginal) | observación |
| --- | --- | --- | ---: | --- |
| `sistema.json` | cuerpo | 1 → 200: 677 → 121 868 B | ≈ 608 | el real de 40 cuerpos pesa 21 841 B (≈ 546 B/cuerpo); el clon de 40 cuerpos de la Tierra da 24 428 B |
| `teclas.json` | acción | 30 acciones | fijo | 740 B; no crece más allá de las 30 acciones |
| `ajustes.json` | — | fijo | — | 260 B sintético / 265 B real |

## 3. Costo de leer por tamaño

Los gigantes son un `partida.json` válido con espacios de cola (el mismo método
de `C21-B`), leído con el lector de producción. `single` es la partida de una
nave (`SaveGameService.LoadFile`); `flota` es el sobre de 3 naves
(`FleetSaveService.LoadFile`), que es la forma del archivo real.

| bytes | lector | ms | alloc MiB | pico WS MiB |
| ---: | --- | ---: | ---: | ---: |
| 1609 | single | 1,2 | 0,0 | 32,6 |
| 5794 | flota | 2,4 | 0,1 | 33,2 |
| 262144 | single | 3,2 | 2,0 | 33,9 |
| 262144 | flota | 4,6 | 2,8 | 34,8 |
| 1048576 | single | 8,2 | 5,0 | 37,6 |
| 1048576 | flota | 17,4 | 7,1 | 39,2 |
| 8388608 | single | 72,0 | 40,1 | 78,2 |
| 8388608 | flota | 135,0 | 64,1 | 78,2 |
| 33554432 | single | 298,9 | 160,3 | 158,7 |
| 33554432 | flota | 436,8 | 256,4 | 172,1 |
| 67108864 | single | 608,7 | 320,6 | 295,5 |
| 67108864 | flota | 988,3 | 512,7 | 309,2 |

**¿Qué tamaño hace la lectura incómoda?** En esta máquina, **32 MiB** ya cuesta
299-437 ms y 160-256 MiB de asignación; **64 MiB** cuesta 609-988 ms y
321-513 MiB. **8 MiB** (72-135 ms) es el borde. La causa no es la RAM
(11,65 GB): es la asignación transitoria (5-8× el tamaño del archivo) y el
bloqueo del hilo que lee.

`C21-B` midió 64 MiB en **423 ms, 320 MiB de asignación y 542 MiB de pico WS**
(`C21-B-EJECUCION.md:176-177`). La asignación se reproduce casi exacta (320,6 MiB
en `single`); el tiempo es 1,44× mayor (608,7 ms) y el pico WS es menor
(295,5 MiB). La diferencia de tiempo no se investigó y se reporta como está.

## 4. Límite propuesto

**1 MiB (1 048 576 B) por archivo.**

### La cuenta

- **Jugador realista** (25 vuelos, catálogo 6122, premio 198 por vuelo;
  `CareerRules.cs:183-191`): `sistema` 21 841 B, `partida` 5794 B, `diseno`
  3240 B (29 piezas), `desafios` 660 B, `carrera` 721 B (30 piezas),
  `mejoras` 189 B, `teclas` 740 B, `ajustes` 265 B. Suma ≈ **33,4 KB**
  (≈ 55,6 KB con los `.bak` observados de `sistema` y `ajustes`).
- **Archivo realista más grande**: `sistema.json` = 21 841 B. **10×** =
  218 410 B.
- **Caso de estrés medido**: 25 naves completas de 29 piezas + 1 tripulante =
  **292 111 B**. Es el peor caso si cada uno de los 25 vuelos deja una nave
  completa en la flota viva; la flota real observada tiene 3 naves pequeñas.
- **1 MiB = 3,59× el caso de estrés** (292 111 B) y **4,80× el 10× del archivo
  realista más grande** (218 410 B). Es la menor potencia de dos con **≥ 3×**
  sobre el caso de estrés medido.
- Contra el archivo real: 1 MiB = **48×** `sistema.json` y **181×**
  `partida.json`.
- Contra la lectura: 1 MiB cuesta **8,2 ms** (individual) / **17,4 ms** (flota)
  y 5,0 / 7,1 MiB de asignación; 32 MiB cuesta 299-437 ms y 160-256 MiB. El
  límite queda **32× por debajo** del tamaño que ya se siente incómodo y **64×
  por debajo** del caso de 64 MiB.

**Sensibilidad** (no cambia la propuesta): 256 KiB es el 10× literal de
`sistema.json` (218 410 B → 262 144 B), pero **rechaza** el caso de 25 naves
completas (292 111 B). 512 KiB lo cubre con solo 1,79×. Si el propietario
prefiere aplicar 10× sobre el caso de estrés, el número sería **≈3 MiB**
(2,92 MB; 4 MiB redondeado a potencia de dos). La propuesta es 1 MiB porque
cubre el peor caso realista con ≥ 3× y su lectura es imperceptible.

### Qué pasa si un archivo lo supera

**No se decide en esta unidad.** Las tres consecuencias, para que el propietario
elija:

| comportamiento | efecto |
| --- | --- |
| **rechazo** | El archivo no se lee; el lector debe caer al `.bak`, a fábrica o a un mensaje. Protege el arranque (el caso de 64 MiB deja de costar ~1 s y 0,3-0,5 GB), pero un archivo legítimo por encima del tope se pierde o se reinicia. |
| **aviso** | Se lee igual y solo informa. No evita el costo de 64 MiB (609-988 ms, 321-513 MiB). |
| **nada** | Comportamiento actual: `PlayerFile.cs:178` lee sin tope; el archivo de 64 MiB sigue costando ~1 s y ~0,5 GB. |

## 5. Dónde habría que aplicarlo (hallazgo)

El tope **no tiene un único punto** hoy:

- `partida.json` (individual y flota) pasa por `PlayerFile.cs:178`
  (`File.ReadAllText`); el respaldo, por `PlayerFile.cs:425`.
- `carrera.json`: `Main.cs:791`, `Editor.cs:2061`.
- `mejoras.json`: `Main.cs:807`, `Editor.cs:2178`.
- `desafios.json`: `Main.cs:4378`, `Hub.cs:119`, `Editor.cs:2148`.
- `teclas.json`: `KeyBindingsStore.cs:192`.
- `ajustes.json`: `GameSettingsStore.cs:62`.
- `diseno.json`: `VesselDesignStore.cs:213`.
- `sistema.json`: `SolarSystemLoader.cs:444`.
- `piezas.json`: `PartLibraryFile.cs:255` (sin llamador de producción).

Además, el arranque lee `partida.json` **al menos dos veces**: `WorldForStart`
(`Main.cs:229`, `:447-456`) y `LoadStartVessels` (`Main.cs:242`). El primero
parsea el sobre hasta tres veces (`IsFleetSave`, `FleetSaveService.FromJson`,
`FleetSaveService.ToJson`; `Main.cs:480-495`). Las cifras de §3 son **por
lector**, así que el costo real del arranque es la suma de esas lecturas.

Un tope aplicado solo en `PlayerFile.Read` cubriría `partida.json` y su `.bak`,
no los otros ocho archivos. Aplicarlo en todos exige una puerta común o repetir
la comprobación en cada lector; esta unidad **no lo implementa**.

## 6. Lo que no se midió

- No se midió el costo de **escribir** un archivo grande (solo lectura). `C21-B`
  midió el corte a mitad de escritura, no el tiempo de escritura completa.
- No se midió el arranque completo de la escena con un `partida.json` grande
  (requiere Godot y el ensamblado de `Ors.Game`); se midió cada lector del
  núcleo y se citó el camino del llamador.
- Las cifras de 64 MiB no reproducen exactamente las de `C21-B`: la asignación
  coincide (320,6 vs 320 MiB), el tiempo es 1,44× mayor (608,7 vs 423 ms) y el
  pico de WS es menor (295,5 vs 542 MiB).
- Los archivos sintéticos usan la forma del archivo real o los serializadores
  de producción; no son una partida jugada más allá de lo observado.

## 7. Evidencia literal

Comandos:

`text
dotnet %LOCALAPPDATA%\Temp\opencode\d6-limite\harness\bin\Debug\net8.0\D6Harness.dll %LOCALAPPDATA%\Temp\opencode\d6-limite gen
dotnet %LOCALAPPDATA%\Temp\opencode\d6-limite\harness\bin\Debug\net8.0\D6Harness.dll %LOCALAPPDATA%\Temp\opencode\d6-limite read fleet %LOCALAPPDATA%\Temp\opencode\d6-limite\synthetic\gigante_flota_64mib.json %LOCALAPPDATA%\Temp\opencode\d6-limite\real\sistema.json flota_64MiB
`

Tamaños reales (copia en `%TEMP%\opencode\d6-limite\real`):

`text
partida.json   5794
carrera.json    194
desafios.json   660
sistema.json  21841
sistema.json.bak 21841
ajustes.json    265
ajustes.json.bak 265
`

Muestras del crecimiento (`GEN|familia|unidad|N|bytes`):

`text
GEN|partida_flota|nave|1|1995
GEN|partida_flota|nave|3|5795
GEN|partida_flota|nave|25|47611
GEN|partida_flota|nave|100|190156
GEN|partida_flota|nave|1000|1900152
GEN|nave_piezas|pieza|3|1748
GEN|nave_piezas|pieza|29|11569
GEN|nave_tripulacion|tripulante|1|1995
GEN|nave_tripulacion|tripulante|8|3374
GEN|flota_completa|nave_29_piezas|25|292111
GEN|flota_completa|nave_29_piezas|100|1168187
GEN|desafios|entrada_4_pasos|3|770
GEN|desafios|entrada_4_pasos|1000|243937
GEN|desafio_pasos|paso|0|174
GEN|desafio_pasos|paso|6|295
GEN|carrera|pieza_desbloqueada|0|90
GEN|carrera|pieza_desbloqueada|29|696
GEN|carrera|pieza_desbloqueada|30|721
GEN|mejoras|mejora|0|48
GEN|mejoras|mejora|6|189
GEN|diseno|pieza|1|169
GEN|diseno|pieza|29|3240
GEN|teclas|accion|30|740
GEN|ajustes|fijo|1|260
GEN|sistema|cuerpo|1|677
GEN|sistema|cuerpo|40|24428
GEN|sistema|cuerpo|200|121868
`

Lecturas (`READ|etiqueta|modo|bytes|ms|allocMiB|peakWSMiB|wsMiB|vessels`):

`text
READ|nave_real_1609B|single|bytes=1609|ms=1.2|allocMiB=0.0|peakWSMiB=32.6|wsMiB=32.6|vessels=1
READ|flota_real_5794B|fleet|bytes=5794|ms=2.4|allocMiB=0.1|peakWSMiB=33.2|wsMiB=33.2|vessels=3
READ|nave_256KiB|single|bytes=262144|ms=3.2|allocMiB=2.0|peakWSMiB=33.9|wsMiB=33.9|vessels=1
READ|flota_256KiB|fleet|bytes=262144|ms=4.6|allocMiB=2.8|peakWSMiB=34.8|wsMiB=34.8|vessels=3
READ|nave_1024KiB|single|bytes=1048576|ms=8.2|allocMiB=5.0|peakWSMiB=37.6|wsMiB=37.6|vessels=1
READ|flota_1024KiB|fleet|bytes=1048576|ms=17.4|allocMiB=7.1|peakWSMiB=39.2|wsMiB=39.2|vessels=3
READ|nave_8MiB|single|bytes=8388608|ms=72.0|allocMiB=40.1|peakWSMiB=78.2|wsMiB=78.2|vessels=1
READ|flota_8MiB|fleet|bytes=8388608|ms=135.0|allocMiB=64.1|peakWSMiB=78.2|wsMiB=78.2|vessels=3
READ|nave_32MiB|single|bytes=33554432|ms=298.9|allocMiB=160.3|peakWSMiB=158.7|wsMiB=138.5|vessels=1
READ|flota_32MiB|fleet|bytes=33554432|ms=436.8|allocMiB=256.4|peakWSMiB=172.1|wsMiB=172.1|vessels=3
READ|nave_64MiB|single|bytes=67108864|ms=608.7|allocMiB=320.6|peakWSMiB=295.5|wsMiB=241.6|vessels=1
READ|flota_64MiB|fleet|bytes=67108864|ms=988.3|allocMiB=512.7|peakWSMiB=309.2|wsMiB=309.2|vessels=3
`

## Key Learnings

- El archivo que más crece con el uso es `partida.json`: **1 900 B por nave** de
  3 piezas y **11 681 B por nave completa** de 29 piezas. El resto está acotado
  por el catálogo o el árbol: `carrera` ≈ 21 B/pieza (máx. 30), `mejoras` ≈ 24
  B/mejora (máx. 6), `desafios` ≈ 244 B/entrada, `diseno` ≈ 110 B/pieza,
  `teclas` y `ajustes` fijos.
- La lectura se vuelve incómoda en **32 MiB** (299-437 ms, 160-256 MiB de
  asignación), no por falta de RAM (11,65 GB) sino por la asignación transitoria
  y el bloqueo del hilo; en **64 MiB** cuesta 609-988 ms y 321-513 MiB.
- Un tope de **1 MiB** cubre con ≥ 3,5× el peor caso realista medido (25 naves
  completas, 292 111 B), cuesta 8-17 ms, y **no tiene un único punto de
  aplicación**: hay al menos nueve lectores y el arranque lee `partida.json` dos
  veces.
