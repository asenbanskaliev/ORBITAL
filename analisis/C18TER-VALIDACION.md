# C18-ter — tercera aceptación independiente (ítem 610)

Auditoría independiente: quien escribe **no participó de ninguna unidad de esta fase** —ni del 596,
ni del 602, ni del 597, ni del 598, ni del 603, ni del 604, ni del 605, ni del 606, ni del 607, ni
del 608, ni del 609— y **no modificó** código, pruebas, `TODO.md`, `tools/` ni `analisis/c00a/`.
Los únicos archivos escritos son este informe y `analisis/cambios/610-cifras-r38.md`.

- **SHA auditado**: `6d3e1901c17aa8d1abd172bb55a83a36f17f45c0` (`docs: abrir el 610, la tercera
  aceptacion`). Árbol limpio antes de escribir (`git status --short` sin líneas).
- **Árbol de trabajo**: `<repo>-worktrees\ors-c18ter` (worktree del 610).
- **Fecha**: 01/12/2026.
- **Entorno**: Windows 11 (`10.0.26200`), Intel Core i7-1165G7,.NET SDK `10.0.301` (proyecto
  `net8.0`), Godot `4.7.2` mono en
  `%LOCALAPPDATA%\Programs\Godot\Godot_v4.7.2-stable_mono_win64\`.

Lectura previa: `analisis/CONTRATO-HANDOFF.md`, `analisis/C18-VALIDACION.md` (596),
`analisis/C18BIS-VALIDACION.md` (602), `analisis/C00A-P1-DUENO.md` (599) y
`analisis/C13-REVISION.md`, más los fragmentos `597-celda`, `603-inercia-sumada`,
`604-fuzz-p1`, `605-propiedades-p1`, `606-capa-juego-puerta` y `607-fuzz-c17`.

---

## 1. Línea base (SHA `6d3e190`)

Cada comando, una vez, en primer plano, con ruta absoluta al `.slnx`/`.csproj` del worktree.

| # | comando | resultado literal | duración |
|---|---|---|---|
| 1 | `dotnet build <repo>-worktrees\ors-c18ter\Ors.slnx` | `Compilación correcta.` · `1 Advertencia(s)` · `0 Errores` (`warning xUnit2013` en `TelemetryTests.cs(232,9)`) | 4,24 s |
| 2 | `dotnet test C:\...\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --no-build` | `Correctas! - Con error:     0, Superado:  1174, Omitido:     0, Total:  1174, Duración: 2 s - Ors.Core.Tests.dll (net8.0)` | 4,40 s |
| 3 | ídem `--list-tests` | **1174** líneas de caso; agrupadas por el cuarto segmento, **155** suites | 1,29 s |
| 4 | `pwsh -NoProfile -File C:\...\tools\verify.ps1` | `[verde] verificacion COMPLETA en verde: build, suite y 28 verificaciones de escena.` (código 0); 28 filas `OK / 0`; `readme: 28 verificaciones sin ventana, coincide con las escenas`; `mixedtest: 35 secciones prometidas y todas impresas` | 24,97 s |
| 5 | `pwsh -NoProfile -File C:\...\tools\cobertura-mutacion.ps1 -ListaTests <captura del punto 3>` | `suites:  155` / `pruebas (filas de --list-tests): 1174` / `suites con auditoria: 155 / 155` / `suites sin auditoria: 0` / `pruebas auditadas: 470 de 1174 (40,0 %)` / `filas de hueco: 41  ->  abiertas 0 | cerradas despues 41` / `470 auditadas + 704 en suites auditadas sin auditar + 0 en suites sin auditar = 1174   [OK]` (código 0) | 8,28 s |
| 6 | `pwsh -NoProfile -File C:\...\tools\verify.ps1 -AutopruebaCodigos` | `[verde] autoprueba de codigos OK: 0 verde, 1 fallo del codigo, 2 fallo del arnes.` (código 0); las cuatro decisiones y las seis corridas forjadas con el número y las palabras esperadas | 0,87 s |
| 7 | `pwsh -NoProfile -File C:\...\tools\verify.ps1 -RutaGodot %USERPROFILE%\godot-que-no-existe-610.exe` | **código 2** con `[arnes] verificacion NO CONCLUYENTE (codigo 2): el arnes no pudo correr 1 verificacion(es) de escena...` | 8,10 s |

**Omitidas: 0.** Las seis cifras del encargo —1174 casos, 155 suites, 28 escenas, `155/155` suites
auditadas, `470/1174` (40,0 %), 0 huecos— **coinciden con el runner del árbol auditado**.

### Los tres códigos de la puerta, ejercidos

`verify.ps1` tiene tres salidas y las distingue con palabras. La autoprueba (punto 6) las forja todas;
el punto 7 ejercita **una de verdad**, extremo a extremo, sin tocar el árbol:

`text
  todo verde                             codigo=0  (sin veredicto: es el verde)
  una escena fallo por si misma          codigo=1  [rojo] verificacion FALLIDA (codigo 1): 1 fallo(s) del build, la suite, una escena o un cruce de documentos.
  el arnes no pudo correr una escena     codigo=2  [arnes] verificacion NO CONCLUYENTE (codigo 2): el arnes no pudo correr 1 verificacion(es) de escena (timeout, Godot ausente o sin Ors.Game.dll). No es un verde.
  fallo el codigo y ademas el arnes      codigo=1  [rojo] verificacion FALLIDA (codigo 1):... Ademas el arnes no pudo correr 1 verificacion(es) de escena (ver arriba).
`

**El código 1 no se ejercitó de verdad**: provocarlo exige romper el build o una escena, y esta
unidad no puede tocar el árbol. Queda como límite declarado en §7 y como diente corto en §6.

### `TODO.md`

Dos coincidencias de `[ ]`: la leyenda de la línea 7 y la fila 610 —esta unidad—. **Ninguna otra fila
abierta**: el bloque de 596 a 610 tiene todo en `[x]` salvo la 610, que es la que este informe cierra.

### La frase que hay que decir con estas palabras

**`155/155` suites es amplitud y `470/1174` (40,0 %) es profundidad.** La primera cifra dice que cada
clase de prueba tiene al menos una fila de mutación; la segunda, que **704 pruebas de suites ya
auditadas no tienen mutante propio**. El script lo imprime así y el árbol de hoy cumple las dos.

---

## 2. Las seis reservas de los dos auditores anteriores

| reserva | qué pedía | verificación de este auditor | estado |
|---|---|---|---|
| **H1** (P2, 596) la nave no se dibuja y hay `ERROR:` de triangulación | umbral sub-píxel y una comprobación que lo delate | `DRAWTEST` de la puerta, línea literal: `DRAWTEST suelo_piezas=3 suelo_puntos=0 orbita_piezas=0 orbita_puntos=1 orbita_centrado=True zoom_piezas=0 zoom_puntos=1 lado_minimo=1 suelo_cuadrilateros=ok orbita_cuadrilateros=ok zoom_cuadrilateros=ok ok=True`. En **ventana real** con instrumento que sí captura (sesión 2): `F6` → `Altura 98,46 km`, `lineas_ERROR_stdout=0`, `lineas_triangulacion=0`, y **la nave dibujada como punto** en la captura. En tierra, la cápsula con su campana de paracaídas **se ve entera** (`610-dpi.png`) | **cerrado como defecto de renderer**; ver §6.2 para un solapamiento de HUD distinto, nuevo |
| **H2** (P1, 596) celda finita `1e160` → inercia `∞` | que la celda no solo sea finita: su cuadrado y el producto con la masa | sonda ejecutable con `ProjectReference` absoluto al `Ors.Core` auditado: `H2 1e160: RECHAZADA SaveGameException: La pieza 'capsule_small' tiene una celda cuyo cuadrado ya no es un numero finito.` | **cerrado** |
| **H3** (P1, 596) cifras vivas vencidas | que las cifras coincidan con su comando | las seis cifras coinciden con el runner (§1). **Pero dos párrafos escritos a mano siguen publicando lo contrario**: `ESTADO.md:44,88` dice `38,5 %`, `:92-103` dice «seis suites sin ninguna fila», `775` filas sobre `452` pruebas, «`suites sin auditoria: 6`» y cierra en `470 + 704 + 18 = 1174` —que suma 1192—; `PRUEBAS.md:646-652` dice «`suites sin auditoria: 6`, y ninguna de las seis es `Fuzz*`» y nombra dos `Fuzz*` entre las seis | **reabierta (R38, P1)**; ver §6.1 |
| **P1 de la inercia suma** (602 §6.1) dos celdas `±1e150` con masa grande | que la magnitud compuesta se acote donde se calcula | sonda del 602 reproducida: `SUMA masa 1e8: RECHAZADA SaveGameException: La partida queda con una inercia que no es un numero finito: la suma de los terminos de ejes paralelos desborda.` Segunda mitad (suma finita sobre el tope): `masa 4e7: RECHAZADA... lleva por encima del tope de la representacion.` Tercera vía, la de flota: `FLOTA: RECHAZADA FleetSaveException: No se pudo reconstruir una nave de la flota: La partida queda con una inercia que no es un numero finito: la suma...`. Borde preservado: `CELDA 1e150 sola, masa de catalogo: ACEPTADA masa=4 inercia=2,66 finita=True` y `NAVE real (dos piezas de catalogo): ACEPTADA masa=4,5 inercia=3,43 … re-guardada 1029 bytes` | **cerrado** |
| **los tres defectos del mundo** (607) | ciclo de jerarquía, semieje traducido, finitud aplicada | `CICLO propio: RECHAZADO SolarSystemException: El cuerpo 'Rock' tiene un ciclo en su jerarquia de padres.` · `CICLO de dos: RECHAZADO... 'B'...` · `SEMIEJE 1e400: RECHAZADO... no tiene un semieje mayor finito y positivo.` · `SEMIEJE negativo: RECHAZADO...` · `RELIEVE 1e400: RECHAZADO... 'MaxTerrainHeight'.` · `ATMOSFERA 1e400: RECHAZADO... 'Atmosphere.Height'.` · `GRAVEDAD cero con hijo: RECHAZADO... 'Sun', que no tiene una masa finita y positiva.` · `DOS RAIZ: RECHAZADO... hay 2.` · y el sistema por defecto sigue entrando: `PorDefecto ida y vuelta: cuerpos=40 raiz='Sun' profundidad_max=2` | **cerrado** |
| **las siete tareas P1** (604, 605, 606) | que existan sus pruebas y sus campañas | `FuzzSolarSystemTests` (7 casos, **0 omitidas**, `FamiliasAplazadas = Array.Empty<string>` en `FuzzSolarSystemTests.cs:131`), `FuzzStructureTests` (2), `PropertyActivationZoneTests` (3), `PropertyCollisionTests` (2), `PropertyCareerFundsTests` (2), `ClavesUsadasEnElJuegoTests` (2) y los tres códigos de `verify.ps1` (§1). Las seis suites están entre las 155 con auditoría (§1, punto 5) | **cerrado para R06, R10, R11, R17, R23, R29 y R37**; R09 y los tres bloqueos siguen siendo decisión del propietario (§5) |

---

## 3. Campañas a 500 casos (semillas fijas)

Los topes son constantes **compiladas**, así que se copió el árbol a
`%TEMP%\opencode\c18ter-campana` (sin `.git`, `bin`, `obj`, `.godot`) y se editó **solo la copia**:
`Samples` 100 → 500 en las nueve suites que lo declaran, `InteriorPoints` 400 → 500 en
`PropertyAtmosphereTests`, el bucle de umbral `i < 100` → `i < 500` en `PropertyThermalTests` y
`CasesPerCampaign` 100 → 500 en `FuzzCorpus`. **Las semillas no se tocaron.** El worktree quedó sin
cambios (verificado con `git status --short`); build de la copia: `0 Errores`, 3,20 s.

| suite | semilla | casos | duración del runner | resultado |
|---|---|---|---|---|
| `PropertyOrbitTests` | 20261201 / 20261202 | 500 | 107 ms | verde (2) |
| `PropertyIntegratorTests` | 20261203 / 20261204 / 20261205 | 500 | 75 ms | verde (3) |
| `PropertyGravityTests` | — (dominio exhaustivo) | 40 cuerpos × 5 × 3 | 14 ms | verde (2) |
| `PropertyAtmosphereTests` | — (malla) | 500 puntos | 18 ms | verde (2) |
| `PropertyCoRotationTests` | 20261206 | 500 | 18 ms | verde (2) |
| `PropertyAeroTests` | 20261207 / 20261208 | 500 | 17 ms | verde (3) |
| `PropertyThermalTests` | — (bucle de umbral) | 500 | 7 ms | verde (3) |
| `PropertyInertiaTests` | 20261209 | 500 | 676 ms | verde (3) |
| `PropertyLimitsTests` | — (enumeración determinista de umbrales) | 500 | 10 ms | verde (3) |
| `PropertyTransferTests` | 20261213 | 500 | 23 ms | verde (2) |
| `PropertyActivationZoneTests` | — (tabla completa, sin muestreo) | 24 celdas de la matriz | 38 ms | verde (3) |
| `PropertyCollisionTests` | 20261207 | 500 | 29 ms | verde (2) |
| `PropertyCareerFundsTests` | 20261209 | 500 | 18 ms | verde (2) |
| `FuzzSaveGameTests` | 20261201 | 500 × 3 campañas | 291 ms | verde (15) |
| `FuzzPartLibraryTests` | 20261201 | 500 | 129 ms | verde (4) |
| `FuzzVesselDesignTests` | 20261201 | 500 | 110 ms | verde (7) |
| `FuzzCareerTests` | 20261201 | 500 × 2 lectores | 86 ms | verde (3) |
| `FuzzKeyBindingsTests` | 20261201 | 500 | 3 s | verde (2) |
| `FuzzChallengeProgressTests` | 20261201 | 500 | 64 ms | verde (2) |
| `FuzzGameSettingsTests` | 20261201 | 500 | 75 ms | verde (2) |
| `FuzzSolarSystemTests` | 20261201 | 500 | 141 ms | verde (7) |
| `FuzzStructureTests` | 20261201 | 500 | 102 ms | verde (2) |
| `OrbitalPropertyTests` | 20261129 | 200 (tope propio, sin tocar) | 8 ms | verde (2) |
| `FlightPropertyTests` | 20261130 | 20 (tope propio, sin tocar) | 84 ms | verde (2) |
| `WorldSettingsTests` | — (dominio) | 360 (tope propio, sin tocar) | 118 ms | verde (15) |
| `ClavesUsadasEnElJuegoTests` | — (estático) | 324 literales | 340 ms | verde (2) |

**Ninguna falló**: `Con error: 0` en las veintiséis. Reloj de pared de las veintiséis corridas:
~40 s; el peor caso es `FuzzKeyBindingsTests` (4,6 s de reloj).

---

## 4. Ventana real

**Una escena por vez en toda la máquina**: `Get-Process Godot*` vacío antes de la primera sesión y
vacío al terminar. Archivos del jugador apartados con hash antes de la primera y devueltos al final.

### Sesión 1 — descenso, aterrizaje y guardado con respaldo (una sola sesión)

`text
Godot_v4.7.2-stable_mono_win64_console.exe --path <repo>-worktrees\ors-c18ter\game
  res://Scenes/Main.tscn --quit-after 200000 --log-file %TEMP%\opencode\c18ter-ventana.log
inicio 19:56:56 · cierre por menú → Salir 20:09 · 0 procesos Godot al cerrar
`

La `partida.json` sembrada (cápsula + 3 paracaídas + 1 tripulante, **300 m sobre suelo seco** en el
ángulo 0,52 rad, 9 m/s de descenso) la escribió un programa de scratch con `ProjectReference`
absoluto al núcleo auditado y el **sistema del jugador** (`SolarSystemLoader.LoadFile` sobre
`sistema.json`), no el de fábrica:

`text
agua=False superficie=316581,117 posicion=(274995,511, 157451,933) velocidad=(-7,81, -4,472) masa=5,2 paracaidas=18
escrito...\partida.json (1896 bytes)
`

Con `F9` (**cargar partida**) y sin ninguna otra entrada:

`text
carga:      Altura 285,6 m · Velocidad 46 m/s (vertical -4 horizontal 46) · Descenso: 4 m/s terminal 4 m/s
            casi terminal · Paracaidas: 3 desplegados area efectiva 18,00 m2 apertura total · masa 5,20 t
            aviso: "Partida cargada. Se abrio el mundo de la partida."
descenso:   112,1 m → 45,8 m → 0,0 m sin entrada del jugador
aterrizaje: Altura 0,0 m · Velocidad 0 m/s (vertical 0 horizontal 0) · Modo apoyada
            [dano: Paracaidas 2x1 61%] · Paracaidas: 3 desplegados area efectiva 18,00 m2 apertura total
            sin linea IMPACT · nave dibujada en pantalla (capsula blanca y campana amarilla)
`

Guardado con respaldo (`F5`, `T` —subir el warp—, `F5`):

`text
tras F5 (2):  partida.json     1910 B  9AD4F0024C0C6566  20:07:26
              partida.json.bak 1910 B  D3624385174F2BA6  20:07:20
diferencia entre vivo y respaldo: WarpIndex 0 -> 1 (Time, posicion, velocidad, modo e integridad identicos)
aviso en pantalla: "Partida guardada en %USERPROFILE%/AppData/Roaming/Godot/app_userdata/Orbital Rocket Simulator/partida.json"
`

El respaldo es **la versión inmediatamente anterior** y el vivo es distinto: la cadena funciona.

### Sesión 2 — instrumento de `ERROR:` en ventana (diferencial del 596)

`text
misma escena, sin --headless, --quit-after 900, stdout y stderr capturados: 16,7 s
F6 a los 5 s -> Altura 98,46 km  apoapsis 100,00 km  periapsis 100,00 km  velocidad 1531 m/s
lineas_stdout=5  lineas_ERROR_stdout=0  lineas_triangulacion_stdout=0
la captura muestra la nave como punto blanco, y el instrumento sí captura (registró
"WARNING: 2 ObjectDB instances were leaked at exit" en la misma corrida)
`

Es el mismo instrumento que el 596 midió contra el código anterior (`1054` líneas `ERROR:
Invalid polygon data, triangulation failed.` en 3 s y **sin** nave): hoy, misma escena y misma tecla,
**0** líneas y nave visible. `--log-file` en ventana **no** sirve como instrumento (esta corrida y la
sesión 1 dejan solo las tres líneas de arranque); por eso el conteo se toma de `stdout`.

### Archivos del jugador: restaurados con hash

`text
ajustes.json       D364B66D8C0C24E9   ajustes.json.bak  6E34526EB15BBCBF
carrera.json       C9EEEFA527B18ED6   desafios.json     3735EEF0E426F237
partida.json       CBA20AFB298A62CA   sistema.json      2A9B166EE4308917
sistema.json.bak   2A9B166EE4308917
`

Los siete hashes son idénticos a los del respaldo inicial. Dos `.bak` que crearon las sesiones
(`partida.json.bak` y `desafios.json.bak`) **no existían antes**; se apartaron a
`%TEMP%\opencode\c18ter-artefactos-sesion\` en vez de borrarlos. `Get-Process Godot*` al cerrar: **0**.

---

## 5. Las siete tareas P1, una por una

| riesgo | tarea | artefacto que la cierra | estado |
|---|---|---|---|
| **R06** | T-C15-01 | `FuzzSolarSystemTests` (7 casos) + campaña a 500 (§3) | **cerrado** |
| **R10** | T-C15-02 | `FuzzStructureTests` (2) + campaña a 500 | **cerrado** |
| **R11** | T-C14-08 | `PropertyActivationZoneTests` (3): matriz estado × acción con motivo y rechazo sin mutar | **cerrado** |
| **R17** | T-C14-13 | `PropertyCollisionTests` (2): momento conservado y restitución `e = 0` con oráculo propio | **cerrado** |
| **R23** | T-C14-16 | `PropertyCareerFundsTests` (2): conservación de fondos con aceptados y rechazados | **cerrado** |
| **R29** | T-C14-18 | `ClavesUsadasEnElJuegoTests` (2): 324 literales de `game/Scripts/*.cs` contra las dos tablas | **cerrado** |
| **R37** | T-C16-04 | `verify.ps1` con tres códigos, `-AutopruebaCodigos` y el código 2 ejercido de verdad (§1) | **cerrado, con diente corto** (§6.4) |

**R09** no se ejecutó y no podía: las 12 divergencias contra
balance del propietario. **R34/R35** siguen bloqueadas por `T-C13-05` (R32) y **R44** por
`T-C13-03` (R20); los tres bloqueos siguen vigentes y siguen siendo decisiones del propietario.

Las filas P1 que el 596 declaró «parciales» y que el 610 no toca —**R16** (cruce de esfera a
velocidad de rieles), **R21** (flota grande y orden), **R36** (el script no imprime qué pruebas
faltan por suite)— siguen **en el mismo estado**. No empeoraron: el script de hoy sigue informando
`Filas no resueltas: 13` y `Filas sin prueba concreta: 36`.

---

## 6. Revisión adversarial de lo que cambió desde el 602

Lectura línea a línea de `SolarSystemLoader` (jerarquía y finitud), `Vessel` (inercia compuesta),
`PlayerFile`/`SaveSlotService` y `verify.ps1` (los tres códigos), más sondas ejecutables en scratch
con `ProjectReference` absoluto al árbol auditado.

### 6.1 Defecto confirmado · P1 (R38) · las cifras vivas volvieron a contradecir su comando

El runner y el script coinciden entre sí (§1). Los **párrafos escritos a mano** no:

| documento | dice | medido hoy |
|---|---|---|
| `ESTADO.md:44` y `:88` | `470 de 1174 pruebas auditadas, **38,5 %**` | `470 de 1174 (40,0 %)`; 452/1174 es 38,5 %, que es el numerador del 601 |
| `ESTADO.md:44` | `(amplitud: **149** suites tienen al menos una fila)` al lado de `155 de 155` | las **155** tienen fila; el script informa `suites sin auditoria: 0` |
| `ESTADO.md:92-95` | «Las **seis suites que siguen sin ninguna fila** son `FuzzSolarSystemTests` …» | esas seis son las que el 608 auditó; hoy no falta ninguna |
| `ESTADO.md:96-97` | «**775** filas de auditoría sobre esas **452** pruebas» | el script: `797` filas sobre `470` pruebas |
| `ESTADO.md:101-102` | «el script informa … `suites sin auditoria: 6`» | el script informa `suites sin auditoria: 0` |
| `ESTADO.md:102-103` | `470 auditadas + 704 … + **18** en suites sin auditar = 1174 [OK]` | `470 + 704 + 18 = **1192**`; el script cierra con `0` y da 1174 |
| `PRUEBAS.md:646-652` | «`suites sin auditoria: 6`, y **ninguna de las seis es `Fuzz*`** (son `FuzzSolarSystemTests`, `FuzzStructureTests`, …)» | `suites sin auditoria: 0`, y dos de las seis que nombra **son** `Fuzz*` |

Es la familia exacta de **R38** y de los ítems 546/588/590/594/601: la cifra se publica en cinco
documentos y se recalcula en uno. Los bloques que **sí** regenera el script
(`analisis/AUDITORIAS-POR-MUTACION.md:108-160`, entre los marcadores) están bien; los que se escriben
a mano quedaron viejos cuando el 608 auditó las seis suites y el 609 subió el total a 1174.
**No se corrigió nada**: los fragmentos quedan en `analisis/cambios/610-cifras-r38.md` para la
pasada única del padre.

### 6.2 Defecto nuevo · P3 · la franja del HUD tapa la nave en vuelo

`WorldRenderer.cs:222` dibuja la nave en el **centro exacto** del viewport (`Vector2 center = size *
0.5f`) y `Hud.cs:234-235` pinta una franja **opaca** del tamaño del texto de telemetría más un
margen. En vuelo la telemetría suma dos líneas que en tierra no están (`Descenso` y
`apoapsis`/`periapsis`), y con eso la franja pasa por debajo del centro y **tapa la nave**:

`text
ventana 1582x853 (DPI aware): franja termina en y=406 en tierra  -> capsula visible en 406..473, centro 426
                              franja termina en y=465 en vuelo   -> nave en 396..456, toda debajo de la franja
ventana 1920x991:             franja 1040x530, centro (960,496)  -> recorte 880..1200 x 420..640: NO hay nave
`

Es un defecto **de maquetación**, no de dibujo: la nave está dibujada (en órbita se ve como punto y
en tierra se ve entera, §2) y no hay ningún `ERROR:`. **No es de esta fase**: `Hud.cs` cambió por
última vez en `f0f4264` y `WorldRenderer.cs` en `ff4266c`, los dos anteriores al 596. No se corrige
acá: la superficie de esta unidad es el informe.

### 6.3 Observación · P3 · el temporal de `PlayerFile` tiene nombre fijo

`PlayerFile.cs:62`: `string temp = target + TempSuffix;`. Dos escritores del **mismo** archivo usan el
mismo temporal. Sonda de concurrencia (dos hilos, 400 escrituras de 64 KiB cada uno, `PlayerFile.Write`
del árbol auditado):

`text
escritores=2 iteraciones=400 por escritor payload=65536 chars
archivo final: 65536 bytes, homogeneo=True
lecturas con contenido mixto o truncado: 0
lecturas vacias: 0
excepciones de E/S capturadas: 15084
  A: IOException: The process cannot access the file '...\partida.json.tmp' because it is being used by another process.
`

El archivo vivo **nunca** quedó a medias, así que la garantía que importa se sostiene; lo que se
degrada es el resultado de la escritura: cuando dos instancias guardan a la vez (el escenario que
`CONTRATO-HANDOFF.md:90-98` documenta como real), **una de las dos falla** en vez de serializarse. Un
temporal único por escritura (`target + "." + Guid` + `TempSuffix`) lo convertiría en dos escrituras
válidas. No es P0/P1: no hay pérdida ni corrupción, y la excepción sale al llamador.

### 6.4 Observación · diente corto de R37

`verify.ps1 -AutopruebaCodigos` forja las seis corridas y afirma los números literales (0/1/2, no las
constantes) y las palabras. Lo que **no** se ejerció es el `exit 1` real: los cuatro
`exit (Get-CodigoDeSalida …)` de las líneas `843`, `858`, `873`, `1194` no tienen ningún caso que los
recorra con un fallo de verdad. El código 0 sí (la puerta completa), el código 2 sí (`-RutaGodot`
inexistente, §1). Romper el build para ver el 1 estaba fuera de la superficie de esta unidad.

### 6.5 Observación · P3 · `SolarSystem.Depth` sigue sin visitados

`SolarSystem.cs:120-131` recorre `current = current.Parent` en un `while` sin conjunto de visitados, y
`Seal` (`:92-97`) sólo cuenta cuerpos sin padre. El invariante acíclico vive **sólo** en
`SolarSystemLoader.RequireAcyclicHierarchy` (`SolarSystemLoader.cs:488-508`), que sí lleva visitados y
se llama antes de cerrar (`:352`). **No encontré ningún camino alcanzable** que meta un ciclo en un
`SolarSystem` sin pasar por el lector: fuera de `SolarSystemLoader.cs:349` sólo
`DefaultSolarSystem.cs:423` asigna `Parent` (construcción literal) y `Seal` no valida ciclos. Queda
como trampa para el día que otra ruta construya jerarquías en memoria, no como defecto de hoy.

### 6.6 Observación menor

`tools/verify.ps1:140` sigue hablando de «las 26 escenas» en un comentario; hoy son 28. Sólo texto.

### 6.7 Lo que se revisó y no tiene defecto

- **`Vessel` (inercia compuesta)**: `MaxInertia = 1e307` (`Vessel.cs:140`), `InertiaError` (`:157-172`)
  distingue no finita de «sobre el tope» y **no recorta** el cálculo (`RecalculateMassProperties`,
  `:596-626`), así que la campaña ve el infinito en vez de un valor disimulado. Las dos puertas lo
  consultan **después** de `RecalculateMassProperties` (`SaveGame.cs:1195-1206`,
  `VesselDesignStore.cs:179-182`) y la ruta de flota lo hereda delegando en `SaveGameService.Load`
  (`FleetSave.cs:229`), verificado con la sonda de §2.
- **`PartCell`**: no se tocó respecto del 597; `MaxCoordinate = 1e150` (`:43`) y `ErrorOf` (`:54-73`)
  siguen acotando el término por pieza. El borde de esa regla sigue leyéndose (§2).
- **`SolarSystemLoader` (finitud y traducción)**: `RequireFinite` sobre `Radius`/`Gravity` (`:274-275`),
  las siete magnitudes del cuerpo (`:285-300`), los siete campos de la atmósfera (`:307-318`),
  `SemiMajorAxis` finito y positivo **antes** de asignar el padre (`:343-347`), padre sin masa
  rechazado (`:371-375`) y `InvalidOperationException` de `ConicOrbit.FromElements` traducida a
  `SolarSystemException` con el código del cuerpo (`:388-393`). El `catch` de `Seal` también traduce
  (`:396-403`).
- **`PlayerFile.Write`** (más allá del temporal fijo): temporal en el mismo directorio,
  `FileOptions.WriteThrough` + `Flush(flushToDisk: true)` (`:83-94`), `File.Replace` con respaldo
  (`:112`), rama sin reemplazo atómico que **aparta el anterior antes de mover el temporal** y lo
  restituye si el segundo `Move` falla (`:121-133`), temporal descartado en el `catch` sin tapar la
  excepción (`:69-73`, `:138-153`), UTF-8 sin BOM (los bytes no cambian por pasar por la puerta). Los
  **doce** escritores de producción pasan por ella (`SaveGame.cs:1010`, `FleetSave.cs:245`,
  `VesselDesignStore.cs:210`, `PartLibraryFile.cs:252`, `SolarSystemLoader.cs:437`,
  `GameSettingsStore.cs:30`, `KeyBindingsStore.cs:179`, `Editor.cs:2082/2162/2184`,
  `Main.cs:4327/4365`); no queda ningún `File.WriteAllText` fuera de `SelfTest.*`.
- **`SaveSlotService`**: la frontera `> 1` es una sola función (`SaveSlotService.cs:26-27`) y la
  usan la escena y `SaveSlotTests`; la sesión 1 la ejerció en la dirección de una nave (1910 B, no el
  sobre).
- **`verify.ps1`**: `Get-CodigoDeSalida` (`:636-642`) es el único lugar que decide el número y
  `Get-PalabrasDelVeredicto` (`:649-668`) el único que arma las palabras; el código 2 gana sólo si no
  hay fallo de código; `$raiz = Split-Path -Parent $PSScriptRoot` (`:339`), independiente del
  directorio de trabajo —el riesgo que `CONTRATO-HANDOFF.md:111-116` describe— y por eso la corrida
  del §1 construyó y probó **este** worktree.

---

## 7. Veredicto

**Aprobado con reservas.**

El criterio literal de C18 —**«ningún P0/P1 confirmado y abierto»**— **no se cumple**, y por un solo
motivo de fondo: **R38 está confirmada y abierta otra vez** (§6.1). No hay ningún P0 abierto, ni
ningún defecto de producto P1 en el código: todo lo que el 596 y el 602 reservaron está cerrado con
evidencia ejecutable (§2), las campañas a 500 casos no encontraron una sola regresión (§3), la ventana
real aterriza, guarda con respaldo y restituye los archivos del jugador con hash idéntico (§4), y las
siete tareas P1 tienen su prueba y su campaña (§5).

Lo que impide el «aprobado» liso, en orden:

1. **R38 (P1) reabierta**: `ESTADO.md:44,88,92-103` y `PRUEBAS.md:646-652` publican cifras que su
   propio comando refuta —`38,5 %` por `40,0 %`, `452` por `470`, `775` por `797`, «`suites sin
   auditoria: 6`» por `0`, y una suma que da 1192 donde dice 1174—. No es un defecto de producto: es
   el documento de entrada del proyecto contradiciéndose. Fragmentos en
   `analisis/cambios/610-cifras-r38.md`.
2. **P3 nuevo (§6.2)**: con la telemetría de vuelo, la franja opaca del HUD tapa la nave en el centro
   de la cámara; en tierra y en órbita se ve. Cosmético, reproducible y no de esta fase.
3. **P3 de robustez (§6.3)**: dos escritores simultáneos del mismo archivo hacen fallar a uno
   (`15084` excepciones en la sonda) en vez de serializarse; el archivo vivo nunca quedó a medias.

### Las decisiones del propietario

No son defectos abiertos, y **tampoco** un cierre liso: sin ellas tres filas P1 no pueden cerrarse.

| decisión | estado | qué desbloquea | documento |
|---|---|---|---|
| **R09** — ¿el catálogo se alinea conmd:49` |
| **R20** — política de versión por archivo (once lectores) | sin aplicar (A/B) | `T-C13-03`, y con ella **R44 / T-C14-20** | `C13-REVISION.md:61-99`, `593` §5 |
| **R32** — ¿qué parte de `game/` se mueve a `Ors.Core` con prueba? | sin decidir | `T-C13-05`, y con ella **R34 / T-C13-07** y **R35 / T-C13-08** | `C13-REVISION.md:39-58` |

Las otras dos que el 596 dejó abiertas siguen igual: **R18/R25** (¿el EVA obedece `NoGravity`?) y
**173** (el ítem aplazado, con análisis entregado).

---

## 8. Lo que no se ejecutó, y por qué

1. **El código 1 de `verify.ps1` de verdad**: provocarlo exige romper el build o una escena; esta
   unidad no toca el árbol. La autoprueba forja las seis corridas y afirma los números literales; el 0
   y el 2 se ejercitaron extremo a extremo (§1).
2. **La campaña de mutación del 587/592** no se repitió: es un procedimiento destructivo sobre `src/`
   (mutar, recompilar, restaurar). No hizo falta: el 608 trajo las seis suites nuevas a `155/155` y el
   script las cuenta hoy.
3. **La recuperación real tras un corte de energía** (el escenario que motiva `PlayerFile`) no se
   provocó. Se verificó la cadena de respaldos en ventana (§4) y se leyó la rama sin reemplazo atómico.
4. **Las 28 escenas en ventana**: se corrieron las que el encargo pide (descenso/aterrizaje, guardado y
   el salto a órbita) más la puerta completa en `--headless` (§1). Las otras 25 sólo están medidas en
   `--headless`.
5. **`tools/cerrar.ps1`** no se ejecutó: reescribe documentos y esta unidad no puede tocarlos.
6. **`FuzzSaveGameTests` con el sobre de flota en ventana**: la sesión 1 guardó una nave. La rama `> 1`
   nave está cubierta por `SAVETEST 10b` en `--headless`.
7. **Campañas de 500 sobre el árbol real**: se corrieron sobre una copia en `%TEMP%`, porque los topes
   son constantes compiladas y la superficie de esta unidad excluye `tests/`. Semillas idénticas; lo
   único distinto es la cantidad de casos.
8. **Directorios de scratch que quedan en disco** (fuera del worktree; los retira el padre cuando
   quiera): `%TEMP%\opencode\c18ter-probe` (sondas), `c18ter-seed` (siembra), `c18ter-race`
   (concurrencia), `c18ter-campana` (campañas), `c18ter-shots` (capturas), `c18ter-jugador` (respaldo
   del jugador), `c18ter-artefactos-sesion` (dos `.bak` de sesión) y `c18ter-orbita.ps1` /
   `c18ter-ventana.log` / `c18ter-orbita*.log`.
9. **Solapamiento de escenas**: ninguna. `Get-Process Godot*` estaba vacío antes de la primera sesión y
   vacío al terminar cada una; la ventana real se hizo en dos sesiones **secuenciales**.

## Key Learnings

- Un guarda sobre la **magnitud compuesta** cierra el caso que el guarda por **término** deja pasar:
  la sonda del 602 (`±1e150` con masa `1e8`) hoy se rechaza por partida, por plano y por flota, y el
  borde legible (`1e150` con masa de catálogo) sigue entrando.
- Se puede cerrar el renderer y seguir sin ver la nave: si la franja opaca del HUD crece con las líneas
  de vuelo y la nave se dibuja en el centro exacto, el defecto cambia de dueño y de gravedad, y sólo
  una captura de ventana real con el recorte del centro lo delata.
- La cifra viva vuelve a vencer **en los párrafos escritos a mano**, no en los que el script regenera:
  `155/155` y `470/1174` son correctos en la tabla y falsos dos pantallas más abajo, en el mismo
  documento.
