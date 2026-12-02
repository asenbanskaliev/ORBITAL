# C21-MATRIZ · Matriz de fallo y canario de persistencia (ítem 638)

Unidad de preparación, no de aceptación. Este documento **no califica** el
estado de la persistencia: lo enumera para que C21 pueda medirlo. Se escribió
leyendo el árbol de `<repo>-worktrees\ors-c21-matriz`; no se ejecutó Godot,
ni `dotnet test`, ni se tocó código, pruebas ni archivos del jugador.

Toda afirmación lleva `archivo:línea` o el nombre de la prueba que la sostiene.
Cuando una consecuencia se sigue del código pero ninguna prueba la recorre, se
marca `[se sigue del código, sin prueba]` y no se cuenta como estado medido.

---

## 0. Alcance, convenciones y estado del árbol

### 0.1 Delta contra `PRE19-P`

`PRE19-P` es el inventario previo a C21. En este árbol, los ítems 626, 629 y 630
ya están implementados, así que sus filas de «no existe» para el lector de
respaldo quedaron viejas:

| capacidad | `PRE19-P` | árbol actual |
| --- | --- | --- |
| lector del `.bak` | «Ningún lector abre el `.bak`» (`PRE19-P.md:128`) | `PlayerFile.Read` (`PlayerFile.cs:129-175`); usado por los cuatro lectores de `partida.json` |
| cuarentena del archivo dañado | no existía | `BrokenLive` y `.danado` (`PlayerFile.cs:82-83`, `:199`, `:261-278`) |
| aviso al jugador | no existía | `PlayerFile.BackupNotice` (`PlayerFile.cs:90-97`), cableado en `Main.cs:242-243` y `BackupNoticeFor` (`Main.cs:549-550`) |
| arranque con respaldo | no existía | `Main.WorldForStart` (`Main.cs:456`), `GameFlow.TutorialsForStart` (`GameFlow.cs:350`), escena 10d (`SelfTest.Save.cs:881-1057`) |

Lo que **no** cambió respecto de `PRE19-P`: los otros ocho lectores siguen
leyendo con `File.ReadAllText` directo, no hay mutex, el temporal tiene nombre
fijo y el respaldo es de una sola generación.

### 0.2 Cuatro verbos, para no confundirlos

| verbo | significado operativo | efecto sobre el disco |
| --- | --- | --- |
| **rechazo** | el lector lanza su excepción controlada | ninguno: leer no escribe (`PlayerFile.cs:111-115`) |
| **degradación** | el llamador atrapa, sigue con fábrica/vacío/carrera nueva y avisa | ninguno al leer; el guardado siguiente sí escribe |
| **recuperación** | la puerta entrega el valor del `.bak` y lo informa con `fromBackup` | ninguno al leer; el guardado siguiente aparta el vivo como `.danado` |
| **pérdida** | el contenido anterior deja de existir en cualquier artefacto | el `.bak` se rotó o se sobrescribió |

### 0.3 Los caminos de lectura medidos

| archivo | lector y línea | ¿pasa por `PlayerFile.Read`? | llamador de producción |
| --- | --- | --- | --- |
| `partida.json` (nave) | `SaveGameService.LoadFile` `SaveGame.cs:1432-1433` | **sí** | el arranque usa flota (`Main.cs:535-537`); este lector no tiene llamador de arranque |
| `partida.json` (flota) | `FleetSaveService.LoadFile` `FleetSave.cs:262-263` | **sí** | `Main.cs:535-537` |
| `partida.json` (mundo) | `SaveGameService.ReadWorld` `SaveGame.cs:843`, vía `ReadWorldForStart` `Main.cs:471-472` | **sí** (`Main.cs:456`) | `Main._Ready` `Main.cs:229` |
| `partida.json` (tutoriales) | `SaveGameService.ReadTutorials` `SaveGame.cs:944` | **sí** (`GameFlow.cs:350`) | `Main._Ready` `Main.cs:232` |
| `diseno.json` | `VesselDesignStore.LoadFile` `VesselDesignStore.cs:213` | **no** | `Editor.cs:2709` |
| `sistema.json` | `SolarSystemLoader.LoadFile` `SolarSystemLoader.cs:443-444` | **no** | `Main.cs:580` |
| `piezas.json` | `PartLibraryLoader.LoadFile` `PartLibraryFile.cs:255` | **no** | **ninguno**: `grep PartLibraryLoader` en `game/` devuelve 0 |
| `teclas.json` | `KeyBindingsStore.Load` `KeyBindingsStore.cs:183-198` | **no** | `GameFlow.EnsureKeyBindingsLoaded` |
| `carrera.json` | `CareerState.FromJson` `CareerState.cs:68` | **no** | `Main.cs:791`, `Editor.cs:2061` |
| `mejoras.json` | `CareerUpgrades.FromJson` `CareerUpgrades.cs:92` | **no** | `Main.cs:807`, `Editor.cs:2178` |
| `desafios.json` | `ChallengeProgress.FromJson` `ChallengeProgress.cs:70` | **no** | `Main.cs:4377-4378`, `Editor.cs:2148`, `Hub.cs:118` |
| `ajustes.json` | `GameSettingsStore.Load` `GameSettingsStore.cs:53-68` | **no** | `GameFlow.Settings` `GameFlow.cs:169` |

`piezas.json` cuenta como lector de R20 pero **no tiene ruta viva**; sus filas
se marcan «formato sin llamador» y no se suman como riesgo activo.

---

## 1. Matriz de fallo (una fila por fallo)

### 1.1 Archivo truncado

Qué debería pasar: rechazo controlado con motivo, sin estado parcial; si hay
`.bak` válido, recuperación informada; si el archivo no existe, no hay
recuperación (la ausencia no es corrupción).

| lector | qué debería pasar | qué pasa hoy | prueba | qué falta |
| --- | --- | --- | --- | --- |
| partida (nave/flota/mundo/tutoriales) | rechazo; `.bak` si valida | rechazo con `SaveGameException` (`SaveGame.cs:1023`); la puerta intenta `.bak` (`PlayerFile.cs:151-174`) | `PersistenceTests.cs:177`; `PlayerFileBackupTests.cs:68`, `:98`, `:196`; escena 10c `SelfTest.Save.cs:778-860` | una prueba por lector de `ReadWorld` y `ReadTutorials` con texto truncado y aserción de rechazo; hoy solo las campañas de fuzz los tocan |
| `diseno.json` | rechazo; el editor avisa y sigue | `DesignException` (`VesselDesignStore.cs:197`) | `VesselDesignTests.cs:122`; fuzz `FuzzVesselDesignTests.cs:73` | prueba del aviso del editor (`Editor.cs:2715-2719`): sin prueba |
| `sistema.json` | rechazo; degradación a fábrica + aviso | `SolarSystemException` (`SolarSystemLoader.cs:424`); `Main` degrada (`Main.cs:582-586`) | `SolarSystemLoaderTests.cs:496` | prueba de la degradación en escena: sin prueba |
| `teclas.json` | rechazo en `FromJson`; fábrica en `Load` | `KeyBindingsException` (`KeyBindingsStore.cs:156`); `Load` devuelve fábrica (`:194-198`) | `KeyBindingsTests.cs:445` | — |
| `carrera.json` | rechazo; carrera nueva + aviso | `CareerException` (`CareerState.cs:77`); `Main` degrada (`Main.cs:788-798`) | campaña `FuzzCareerTests.cs:74-111` con las familias compartidas (`FuzzCorpus.cs:51-60`); la campaña admite rechazo o carga y no afirma cuál | rechazo dedicado, y la rama de carrera rota de `LoadCareerProgress` (`Main.cs:788-798`): la escena solo prueba mejoras rotas (`SelfTest.World.cs:1266-1271`) |
| `mejoras.json` | rechazo; sin mejoras + aviso | `CareerException` (`CareerUpgrades.cs:103`); `Main` degrada (`Main.cs:805-813`) | escena `SelfTest.World.cs:1264-1271` | rechazo dedicado; aviso del editor (`Editor.cs:2095-2105`): sin prueba |
| `desafios.json` | rechazo; progreso vacío + aviso | `ChallengeException` (`ChallengeProgress.cs:79`); tres llamadores degradan (`Main.cs:4380-4384`, `Editor.cs:2150-2154`, `Hub.cs:121-129`) | fuzz `FuzzChallengeProgressTests.cs:117` | rechazo dedicado y las tres degradaciones: sin prueba |
| `ajustes.json` | nunca lanza; fábrica | truncado → `JsonException` → `Default` (`GameSettingsStore.cs:46-49`) | `GameSettingsTests.cs:95` (vacío) | truncado específico con archivo real: sin prueba (el camino es el mismo que «vacío») |
| `piezas.json` (sin llamador) | rechazo | `PartLibraryException` (`PartLibraryFile.cs:239`) | `PartLibraryTests.cs:242` | — |

### 1.2 Archivo corrupto

Qué debería pasar: igual que truncado, más el caso incómodo: **una corrupción
que sigue siendo JSON válido no es detectable por forma**. El formato no lleva
hash ni checksum; `SaveGame.Load` valida rangos y finitud (`SaveGame.cs:1014-1048`),
no integridad. Un dígito cambiado en `Funds` produce un archivo válido con otro
saldo.

| lector | qué debería pasar | qué pasa hoy | prueba | qué falta |
| --- | --- | --- | --- | --- |
| partida (4 lectores) | rechazo o recuperación; nunca estado parcial | rechazo del JSON inválido; `.bak` si valida; `SaveGame.Load` rechaza números no finitos, celdas desmedidas y etapas fuera de rango (`FuzzSaveGameTests.cs:281`, `:295`, `:312`, `:450`) | `PlayerFileBackupTests.cs:68-125`; fuzz `FuzzSaveGameTests.cs:87`, `:107` | corrupción semántica (valor válido, contenido falso) no se detecta: no hay prueba ni mecanismo |
| `diseno.json` | rechazo + aviso | `DesignException`; el editor sigue (`Editor.cs:2715-2719`) | `VesselDesignTests.cs:122`; fuzz `FuzzVesselDesignTests.cs:73` | aviso: sin prueba |
| `sistema.json` | rechazo + fábrica + aviso | `SolarSystemException`; `Main.cs:582-586` | `SolarSystemLoaderTests.cs:496`; fuzz `FuzzSolarSystemTests.cs:142` | degradación: sin prueba |
| `teclas.json` | `Load` → fábrica | `FromJson` rechaza el JSON roto (`KeyBindingsStore.cs:154-157`); `Load` devuelve fábrica (`:194-198`) | `KeyBindingsTests.cs:445`; archivo bloqueado `:876` | — |
| `carrera.json` | rechazo; carrera nueva + aviso | `CareerException`; `Main.cs:788-798`; editor `Editor.cs:2063-2070` | fuzz `FuzzCareerTests.cs:74` | ver 1.1 |
| `mejoras.json` | rechazo; sin mejoras | `Main.cs:805-813` | escena `SelfTest.World.cs:1266-1271` | ver 1.1 |
| `desafios.json` | rechazo; vacío + aviso | `Main.cs:4380-4384` | fuzz `FuzzChallengeProgressTests.cs:117` | ver 1.1 |
| `ajustes.json` | fábrica silenciosa | `Default` (`GameSettingsStore.cs:46-49`) | `FuzzGameSettingsTests.cs:49` | — |

Caso que se sigue del código: dos fuentes para el mismo archivo. `ReadWorld`
**no mira la versión** (`SaveGame.cs:843-861`). Con un `partida.json` vivo `Version: 6`, el mundo y los
tutoriales se leen del vivo (ambos validadores no comparan versión) y las naves
se rechazan en `SaveGame.cs:1031-1034`; la puerta intenta el `.bak` y, si el
respaldo es v5, las naves salen del respaldo. Resultado: mundo del archivo
rechazado, naves del respaldo, un solo aviso `[se sigue del código, sin prueba]`.
Es la asimetría B3 de C13 §3-B3 vista desde el arranque, y hoy no hay prueba que
la recorra.

### 1.3 Archivo vacío

Qué debería pasar: mensaje propio («está vacío») distinto del de archivo roto, o
degradación declarada; nunca un valor por defecto silencioso donde el archivo
existe.

| lector | qué debería pasar | qué pasa hoy | prueba | qué falta |
| --- | --- | --- | --- | --- |
| `SaveGameService.Load` | rechazo con motivo | texto vacío → `JsonException` → «no es JSON válido» (`SaveGame.cs:1021-1024`); «está vacía» solo con raíz `null` (`:1026-1029`) | no hay prueba dedicada: `PersistenceTests.cs:177` cubre JSON inválido, no el archivo de 0 bytes | prueba dedicada: un archivo de 0 bytes no se distingue de uno corrupto por el mensaje |
| flota | rechazo con mensaje de vacío | **sí**: `IsNullOrWhiteSpace` → «La flota guardada esta vacia» (`FleetSave.cs:161-164`) | `PersistenceGuardTests.cs:167-172` (texto en blanco) | archivo de 0 bytes real: la prueba usa texto en blanco, no un archivo |
| mundo / tutoriales (bloques de `partida.json`) | rechazo con motivo | vacío → `JsonException` → «no es JSON válido» (`SaveGame.cs:852`, `:953`) | campañas `CampanaDeAjustesDeMundo` (`FuzzSaveGameTests.cs:158`) y `CampanaDeProgresoDeTutoriales` (`:197`) | prueba dedicada del archivo de 0 bytes: sin prueba |
| `diseno.json` | rechazo | vacío → `JsonException`; «está vacío» solo con `null` (`VesselDesignStore.cs:195-203`) | `VesselDesignTests.cs:130` prueba un diseño **sin piezas**, no un archivo vacío | archivo de 0 bytes: sin prueba |
| `sistema.json` | rechazo | vacío → `JsonException` (`SolarSystemLoader.cs:422-425`); «está vacío» con `null` (`:427-430`) | `SolarSystemLoaderTests.cs:496` | archivo de 0 bytes: sin prueba |
| `piezas.json` (sin llamador) | rechazo | vacío → `JsonException`; «está vacío» solo con `null` (`PartLibraryFile.cs:242-245`) | `PartLibraryTests.cs:242` prueba `"null"`, no un archivo vacío | — |
| `teclas.json` | rechazo explícito | **sí**: «El archivo de teclas está vacío» (`KeyBindingsStore.cs:143-146`, `:159-162`); `Load` → fábrica (`:194-198`) | `KeyBindingsTests.cs:856`, `:866` | — |
| `carrera.json` / `mejoras.json` / `desafios.json` | rechazo | vacío → `JsonException`; «está vacío» solo con `null` (`CareerState.cs:80-83`, `CareerUpgrades.cs:106-109`, `ChallengeProgress.cs:82-85`) | sólo campañas de fuzz | dedicada por lector: sin prueba |
| `ajustes.json` | fábrica declarada | vacío → `Default` (`GameSettingsStore.cs:36-39`) | `GameSettingsTests.cs:95` | — |

Lectura de la fila: **sólo `teclas.json` y la flota distinguen «vacío» de
«roto»** (`KeyBindingsStore.cs:143-146`, `FleetSave.cs:161-164`). En los demás,
el archivo de 0 bytes recibe el mensaje de JSON inválido, que es correcto pero no
permite al jugador entender que el archivo quedó vacío. Además, ninguna de estas
pruebas abre un archivo de 0 bytes en disco: pasan el texto por `FromJson` o
`LoadFile` sobre contenido corrupto, y la flota usa texto en blanco
(`PersistenceGuardTests.cs:169`).

### 1.4 Archivo gigante

Qué debería pasar: decidir un tope (ver §3, D6). Hoy no hay tope: todos los
lectores leen el archivo completo a memoria antes de validar
(`PlayerFile.cs:140`; `GameSettingsStore.cs:62`; `KeyBindingsStore.cs:192`;
`SolarSystemLoader.cs:444`; `VesselDesignStore.cs:213`; `PartLibraryFile.cs:255`;
`Main.cs:791`, `:807`, `:4378`).

| lector | qué debería pasar | qué pasa hoy | prueba | qué falta |
| --- | --- | --- | --- | --- |
| todos | rechazo por tamaño o lectura acotada | ningún límite en producción; el único tope es de prueba: 1 MiB (`FuzzCorpus.cs:30`, `:108-120`) | familias `gigante-valido` y `gigante-basura` (`FuzzCorpus.cs:58-59`) en cada campaña | ninguna prueba con archivo mayor a 1 MiB; ninguna prueba de archivo mayor a la memoria |
| partida | no recuperar de `OutOfMemoryException` | `IsFatal` excluye OOM de la recuperación (`PlayerFile.cs:367-368`), así que un gigante que agota memoria no se "recupera" con basura del `.bak` | ninguna | prueba de ese borde: sin prueba |

Nota: la campaña de partida sí acota estructuras internas (índice de etapa,
celdas), pero eso es validación semántica, no tamaño de entrada
(`UnIndiceDeEtapaDesmedido_SeRechaza`, `FuzzSaveGameTests.cs:450`;
`UnaCeldaFinitaEnorme_SeRechaza`, `:312`). Un archivo de 2 GB se intenta leer
igual.

### 1.5 Versión desconocida

Qué debería pasar: cada lector declara rango y lo aplica (eso ya pasa); lo que
está en discusión es la **política común** (ver §3, D1).

| lector | control | rango | prueba de rechazo | hueco |
| --- | --- | --- | --- | --- |
| `SaveGame` | rango `SaveGame.cs:1031-1034` | 1..5 (`:511`, `:517`) | `PersistenceTests.cs:224`; piso 0 en `PersistenceGuardTests.cs:33` | techo no probado en una prueba dedicada del lector de archivo (sí en `Load`) |
| `FleetSave` | rango por nave `FleetSave.cs:304-310`, `:364-369` | 1..5 heredado | `FleetSaveTests.cs:616` | — |
| `VesselDesign` | rango `VesselDesignStore.cs:90-93` | 1..2 (`:31`, `:37`) | `VesselDesignTests.cs:139`; `VersionDatosPorPiezaTests.cs:163` | piso y techo en la misma prueba: cubierto |
| `SolarSystemLoader` | igualdad `SolarSystemLoader.cs:235-239` | 1 | `SolarSystemLoaderTests.cs:504` (9) | piso 0 y versión actual: sin prueba |
| `PartLibraryLoader` | igualdad `PartLibraryFile.cs:139-142` | 1 | `PartLibraryTests.cs:253` (9) | piso 0 y actual: sin prueba; formato sin llamador |
| `KeyBindings` | igualdad `KeyBindingsStore.cs:164-169` | 1 | `KeyBindingsTests.cs:409`, mensaje exacto `:418`; `:423` (fábrica) | piso 0: sin prueba |
| `CareerState` | igualdad `CareerState.cs:85-89` | 1 | **ninguna dedicada**; indirecta en `PlayerFileTests.cs:281-282` | rechazo con mensaje exacto: falta |
| `CareerUpgrades` | igualdad `CareerUpgrades.cs:111-115` | 1 | **ninguna**; el fuzz solo trae `version-cero` (`FuzzCareerTests.cs:70`), no `version-futura` | rechazo y techo: faltan |
| `ChallengeProgress` | igualdad `ChallengeProgress.cs:87-91` | 1 | **ninguna dedicada**; familias `version-cero` y `version-futura` (`FuzzChallengeProgressTests.cs:92-93`) que la campaña no afirma | rechazo con mensaje: falta |
| `TutorialProgress` | igualdad `TutorialProgress.cs:76-79` | 1 | **ninguna dedicada**; ida y vuelta en `TutorialTests.cs:220` | rechazo: falta |
| `GameSettings` | **sin control** | — | — | el archivo no lleva campo `Version` (no existe la propiedad; solo `CurrentVersion` en `GameSettings.cs:12`), y una clave `Version` futura se ignora porque las opciones no prohíben miembros desconocidos (`GameSettingsStore.cs:15-18`) |

Consecuencias de la política actual, con su evidencia:

- **Pérdida propia (B1)**: `carrera.json` rechazado → `CareerRules.NewCareer`
  (`Main.cs:796-798`) → el primer aterrizaje lo escribe (`Main.cs:4438`) y
  `mejoras.json` se sigue leyendo sobre la carrera nueva (`Main.cs:800-815`).
  La copia anterior solo sobrevive si el guardado siguiente la manda al `.bak`
  (`PlayerFileTests.cs:262-304`), y ese `.bak` es de una generación.
- **Pérdida ajena (B2)**: un `sistema.json` nuevo deja `partida.json`
  apuntando a un cuerpo que ya no existe (`SaveGame.cs:1037-1038`).
- **Respaldo heredado**: un `.bak` escrito por una compilación más nueva también
  es rechazado por los siete lectores de igualdad; la recuperación del 626 no
  resuelve R20, lo hereda (`PlayerFile.cs:103-110`).

### 1.6 Escritura a medias

Qué debería pasar: o queda el archivo nuevo entero, o queda el anterior; nunca
medio archivo, y nunca un temporal en la ruta viva.

Lector afectado: los once, a través de los doce escritores. El fallo ocurre en la
escritura y lo sufre la lectura siguiente.

| camino | qué pasa hoy | prueba | qué falta |
| --- | --- | --- | --- |
| la ruta viva no se abre para escritura | temporal en el mismo directorio, `FileOptions.WriteThrough`, `Flush(flushToDisk: true)` (`PlayerFile.cs:226-240`) | `PlayerFileTests.cs:91-108` (no quedan temporales) | — |
| el temporal no se puede escribir | se descarta y el vivo no se toca (`PlayerFile.cs:205-214`, `:308-323`) | `PlayerFileTests.cs:111-129`; carrera `:307-321` | disco lleno real o permiso denegado de punta a punta: sin prueba (la prueba ocupa el temporal con un directorio) |
| el intercambio falla | el vivo queda como estaba; el temporal se descarta (`:280-283`, `:205-214`) | `PlayerFileTests.cs:132-150` | — |
| **rama sin `File.Replace`** | aparta al `.bak`, mueve el temporal y restituye si falla (`PlayerFile.cs:284-304`) | **ninguna**: no hay prueba con `PlatformNotSupportedException` (`grep` en `tests/`: 0) | las 21 líneas del camino alternativo están sin ejercer |
| escritura multiarchivo | tres escrituras separadas (`Editor.cs:2125-2130` → `:2082`, `:2184`, `:2162`) | ninguna | un corte entre la segunda y la tercera deja carrera y desafíos avanzados con mejoras viejas: sin prueba |

### 1.7 Corte a mitad (corte de energía o cierre forzado)

Qué debería pasar: un estado post-corte determinista y reconciliable al arrancar
(qué quedó, qué se descarta, qué se adopta).

Lector afectado: los once, en el arranque posterior al corte.

| aspecto | qué pasa hoy | prueba | qué falta |
| --- | --- | --- | --- |
| contenido antes del intercambio | se fuerza a disco (`PlayerFile.cs:238-239`) | — | — |
| directorio | **no se fuerza**: no hay `Flush` del directorio | **ninguna** | la durabilidad del renombre tras un corte no está verificada por ninguna prueba |
| `.tmp` huérfano | nadie lo mira ni lo borra: en producción `TempSuffix` solo se usa para componer la ruta (`PlayerFile.cs:203`); ningún camino de arranque lo lee | **ninguna** | destino del huérfano: adoptar, borrar o ignorar, con prueba |
| ventana sin archivo vivo | existe en la rama sin reemplazo atómico (`PlayerFile.cs:286-295` lo documenta) | ninguna | el caso «corte dentro de esa ventana» no se puede provocar hoy: no hay costura de inyección |
| `.danado` acumulado | nunca se borra (`PlayerFile.cs:263`) | — | crecimiento sin límite: sin prueba ni política |

### 1.8 Dos instancias a la vez

Qué debería pasar: decidir si se permite (ver §3, D5). Hoy no hay árbitro.

Lector afectado: los once, y los doce escritores que comparten la misma puerta.

| mecanismo | qué pasa hoy | evidencia |
| --- | --- | --- |
| mutex o archivo de bloqueo | **no existe**: `grep Mutex\|SingleInstance` en `src/` y `game/`: 0 coincidencias | — |
| temporal | nombre fijo `target + ".tmp"` (`PlayerFile.cs:203`) | dos escritores sobre el mismo archivo comparten el temporal |
| exclusión | `FileShare.None` dura solo mientras el temporal está abierto (`PlayerFile.cs:228-239`) | no cubre la ventana entre el cierre y el intercambio |
| respaldo | `File.Replace` rota una sola generación (`PlayerFile.cs:282`) | dos guardados seguidos y la versión previa al incidente ya no está |

Consecuencia: si A escribe el temporal, lo cierra y B reabre el mismo temporal
(`FileMode.Create`) antes de que A llame a `Swap`, A publica el contenido de B y
ninguno recibe error; los dos procesos siguen con estados en memoria distintos
`[se sigue del código, sin prueba]`. La rotación del `.bak` agrava el caso: la
copia previa al incidente se pierde en el mismo movimiento. Prueba: **ninguna**.
El único registro es el incidente real del 01/12/2026
(`CONTRATO-HANDOFF.md:90-98`: «se perdieron `partida.json` y `desafios.json` del
jugador por esta superposición»).

### 1.9 `.bak` bueno con vivo roto

Qué debería pasar: cargar, informar, conservar el vivo y no destruir la copia
sana en el guardado siguiente.

| archivo | recuperación | aviso | cuarentena al guardar | prueba |
| --- | --- | --- | --- | --- |
| `partida.json` (nave) | **sí** (`SaveGame.cs:1432-1433`) | `fromBackup` → `PlayerFile.BackupNotice` | **sí** (`.danado`) | `PlayerFileBackupTests.cs:68`; `PlayerFileQuarantineTests.cs:69` |
| `partida.json` (flota) | **sí** (`FleetSave.cs:262-263`) | ídem | **sí** | `PlayerFileBackupTests.cs:98`; escena 10c `SelfTest.Save.cs:819-841` |
| `partida.json` (mundo) | **sí** (`Main.cs:456`) | el aviso de las naves sirve para los tres | **sí**, por ruta | escena 10d `SelfTest.Save.cs:963`, `:1006-1018` |
| `partida.json` (tutoriales) | **sí** (`GameFlow.cs:350`) | ídem | **sí** | escena 10d `SelfTest.Save.cs:964`, `:1009-1010` |
| `diseno.json` | **no** | — | — | — |
| `sistema.json` | **no** | — | — | — |
| `teclas.json` | **no** | — | — | — |
| `carrera.json` / `mejoras.json` / `desafios.json` | **no** | — | — | — |
| `ajustes.json` | **no** | — | — | — |

Reglas que la recuperación **no** garantiza hoy, y su prueba:

1. **El vivo sano le gana al respaldo viejo**: probado en
   `PlayerFileBackupTests.cs:133-150` (el respaldo no se abre si el vivo valida).
2. **Con los dos roto, sale el error del vivo, no el del respaldo**: probado en
   `PlayerFileBackupTests.cs:172-212`.
3. **La ausencia del vivo no resucita el respaldo**: probado en
   `PlayerFileBackupTests.cs:240-258`.
4. **Una lectura que acepta el mismo texto no desarma la cuarentena**: probado en
   `PlayerFileQuarantineTests.cs:193-219`.
5. **El `.bak` no se reescribe al recuperar**: recuperar no toca el disco
   (`PlayerFile.cs:111-115`). El vivo sigue roto hasta el guardado siguiente; si
   el jugador no guarda, cada arranque vuelve a recuperar y a avisar.
6. **La copia sana sobrevive un guardado, no dos**: tras la cuarentena, el
   guardado 1 deja el `.bak` intacto (`PlayerFile.cs:261-278`), pero el guardado
   2 vuelve a rotar el respaldo (`:282`, `BrokenLive` consumido en `:218`). La
   secuencia está medida en `PlayerFileQuarantineTests.cs:132-154`: el segundo
   guardado deja en el `.bak` el estado posterior a la cuarentena, no la copia
   previa al incidente. Que eso sea aceptable es D4, no un hueco de prueba.
7. **El respaldo puede tener otra forma**: el `.bak` de un sobre puede ser la
   partida individual anterior y el lector de flota acepta las dos formas
   (escena 10c, `SelfTest.Save.cs:819-841`).

---

## 2. El canario: cómo se detecta una pérdida de datos

El canario no es una prueba de unidad nueva: es un procedimiento reproducible
que se corre antes y después de un ejercicio, y cuyo resultado es un veredicto
por archivo. Vive fuera de `tests/` porque mide el disco del jugador, no una
función.

### 2.1 Qué se captura

Antes del ejercicio, sobre el directorio de datos del jugador, por cada artefacto
existente —`nombre.json`, `nombre.json.bak`, `nombre.json.tmp`,
`nombre.json.danado`—:

- nombre exacto,
- longitud en bytes,
- **SHA-256 del archivo completo**,
- y, para los archivos con estado, los valores testigo leídos con el lector real
  (`Funds`, `CompletedMissions`, ids de tutoriales, ids de mejoras, pasos de
  desafíos, `TerrainSeed`).

El testigo se guarda en un directorio temporal **fuera del árbol** (por ejemplo,
`%TEMP%`, nunca dentro del worktree), junto con la fecha y el comando que se
ejecutó. El hash se calcula sobre los bytes, no sobre el texto normalizado: dos
archivos con el mismo contenido semántico y distinto orden de claves son
archivos distintos.

Después del ejercicio se repite la captura, incluidos los sufijos que no existían
antes.

### 2.2 Las cuatro comparaciones

| # | comparación | qué prueba | qué NO prueba |
| --- | --- | --- | --- |
| **C1** | `hash(vivo, después) == hash(vivo, antes)` | **«no se perdió»**: el archivo vivo no fue reescrito ni truncado; la lectura no escribió | que el valor leído sea el del archivo (una lectura puede ignorar el archivo y usar fábrica) |
| **C2** | los bytes cuyo SHA-256 coincide con `hash(antes, vivo)` aparecen **íntegros** en algún artefacto de después (vivo, `.bak`, `.tmp`, `.danado`) | **«se conservó el contenido anterior»**: los bytes previos existen y se sabe dónde | que el juego los use; sólo que existen |
| **C3** | la coincidencia de C2 es **exacta**, no semántica | que «se conservó» no se satisface con un archivo re-serializado equivalente (mismos valores, distinto orden o espacios) | nada más: un archivo byte-idéntico en `.tmp` es «conservado» aunque nadie lo abra |
| **C4** | repetir el ejercicio con **dos guardados** y volver a aplicar C2 sobre el hash inicial | que la copia no se degrada por generaciones: el `.bak` es de una sola (`PlayerFile.cs:282`) y el segundo guardado la rota | durabilidad tras un corte de energía |

### 2.3 «No se perdió» no es «se conservó el contenido anterior»

La distinción es la razón de ser del canario, y se ve en el caso B1:

- **C1** mira el archivo vivo. Si el juego carga la carrera, falla, arranca una
  nueva y el primer aterrizaje la escribe, el vivo **cambió**: C1 da «perdió»,
  correctamente.
- **C2** mira el conjunto. Los bytes del saldo anterior (`Funds: 4321`) pueden
  seguir en el `.bak` (`PlayerFileTests.cs:301-303`): C2 da «conservado».
- **C3** impide que un archivo nuevo con el mismo saldo pase por «conservado»:
  sólo la igualdad byte a byte cuenta.
- **C4** es la trampa real: después del primer guardado el `.bak` tiene la copia
  buena; después del segundo, la copia buena ya no está. Un canario de un solo
  guardado declara «conservado» un estado que el jugador ya perdió. Para
  `partida.json` la rotación ya está medida en `PlayerFileQuarantineTests.cs:132-154`;
  lo que falta es la comparación por hash y la misma medida para los ocho
  archivos sin lector de respaldo.

Formulación corta para el informe del canario:

`text
vivo_intacto      = C1 por archivo                      -> "no se perdió"
copia_conservada  = C2 + C3 por archivo                 -> "se conservó el contenido anterior"
copia_sostenida   = C4 tras el segundo guardado         -> "la copia sobrevive la generación"
`

Un archivo puede dar `vivo_intacto = false` y `copia_conservada = true` (el caso
B1 recuperable: el vivo cambió y los bytes anteriores están en el `.bak`), o las
dos en falso (B1 sin respaldo: el vivo cambió y los bytes anteriores no están en
ningún artefacto; es el caso del primer guardado, que no deja `.bak`,
`PlayerFileTests.cs:77-88`). `vivo_intacto = true` sólo dice que el ejercicio no
escribió ese archivo; no dice que el valor se haya usado. Las dos columnas se
informan por separado y no se suman.

### 2.4 Qué no prueba el canario

- No prueba que el lector haya usado el valor: un hash intacto es compatible con
  una degradación silenciosa a fábrica. Para eso hace falta el testigo de §2.1
  leído por el lector real.
- No prueba durabilidad: el corte de energía necesita inyección de fallo en
  `Swap`, que hoy no existe (§1.7).
- No prueba concurrencia: con dos instancias, el testigo de después puede ser
  coherente y aun así haber perdido lo que la otra instancia creía guardado. El
  canario de concurrencia necesita dos procesos y un testigo por proceso.
- Un `.tmp` o un `.danado` presentes son **evidencia de incidente**, no de
  pérdida: por sí solos no cambian el veredicto de C1..C4.

### 2.5 Dónde tiene que correr primero

Los huecos que hoy no tienen ninguna prueba y que el canario puede medir sin
tocar código:

1. **Los ocho archivos sin lector de respaldo** (§1.9): guardar dos veces y
   aplicar C2 y C4. Para `partida.json` la rotación está probada con aserciones
   (`PlayerFileQuarantineTests.cs:132-154`), pero no existe el mismo veredicto por
   hash para `carrera`, `mejoras`, `desafios`, `diseno`, `sistema`, `teclas`,
   `ajustes` y `piezas`.
2. **Dos instancias** (§1.8): dos procesos, un guardado cada uno, comparar C2 y
   C4 por proceso. Es el único incidente con registro real y no tiene
   reproducción.

---

## 3. Casos que exigen decisión del propietario (`contrato_persistencia`)

Ninguna de estas decisiones se toma en esta unidad. Cada una cambia qué archivos
del jugador se aceptan y cuáles se rechazan; por eso van con opciones y
consecuencia, no con recomendación.

### D1 · Doctrina de versión

| opción | qué acepta | consecuencia |
| --- | --- | --- |
| (a) unificar en rango, piso inmóvil | toda versión entre 1 y la actual | cada subida futura obliga a que el lector nuevo siga abriendo el archivo viejo; el formato no se puede romper nunca |
| (b) unificar en igualdad | solo la versión actual | cada subida invalida los archivos viejos por diseño; la única recuperación es el `.bak`, que es de una generación y manual en nueve de once lectores |
| (c) dejar por archivo y exigir tabla + tres bordes probados | lo que decida cada lector | no cambia el contrato de datos hoy, pero deja la asimetría para siempre y el jugador no puede predecir qué sobrevive a una actualización |

Afecta a los once lectores de §1.5. Cambia qué archivos dejan de abrirse al
actualizar el juego: es una decisión de producto.

### D2 · Alcance de la recuperación automática

| opción | qué se recupera | consecuencia |
| --- | --- | --- |
| (a) solo `partida.json` (hoy) | naves, mundo y tutoriales | el resto sigue degradando a fábrica o a estado nuevo con aviso; la carrera y los desafíos se pierden aunque exista `.bak` sano |
| (b) los nueve archivos con lector | todo lo que tenga `.bak` válido | nueve llamadores nuevos que tienen que avisar; el aviso tiene que alcanzar al editor y al hub, no solo al vuelo |
| (c) solo los archivos cuyo estado no se puede reconstruir | carrera, mejoras, desafíos, diseño, sistema | menos avisos; `ajustes.json` y `teclas.json` se quedan en fábrica por decisión, no por olvido |

### D3 · Política de anuncio y reescritura tras recuperar

| opción | qué ve el jugador | consecuencia |
| --- | --- | --- |
| (a) silenciosa y sin reescribir | nada | cada arranque vuelve a recuperar del `.bak`; la copia sana queda a un guardado de distancia |
| (b) avisada y sin reescribir (hoy) | un aviso por arranque | el jugador sabe, pero el archivo vivo sigue roto y el aviso se repite hasta que guarde |
| (c) avisada y reescrita | un aviso una vez | hay que decidir qué se escribe: ¿el valor recuperado sobre el vivo? Si sí, la próxima lectura ya no recupera y el `.bak` queda como única copia sana; si el guardado falla, se pierde el rastro del daño |

### D4 · Retención de copias

| opción | qué sobrevive | consecuencia |
| --- | --- | --- |
| (a) una generación (hoy) | la versión inmediatamente anterior | dos guardados después de un incidente y la copia previa ya no existe (§1.9, regla 6) |
| (b) N generaciones | las últimas N | más disco por archivo y una política de poda que hoy no existe |
| (c) diario/append-only | todo | el formato de archivo cambia y el costo de escritura crece |

Incluye decidir si `.danado` se conserva para siempre (`PlayerFile.cs:263`).

### D5 · Instancia única

| opción | qué se acepta | consecuencia |
| --- | --- | --- |
| (a) instancia única con mutex o archivo de bloqueo | un solo proceso escribe | hay que elegir el comportamiento del segundo proceso: esperar, avisar o negarse a arrancar |
| (b) temporal de nombre único por proceso | varias instancias escriben sin compartir temporal | no evita que dos guardados se pisen en el `.bak`; el último gana y el otro no se entera |
| (c) permitir concurrencia y declarar «gana el último» | nada se bloquea | el incidente del 01/12 puede repetirse; el contrato tiene que decir que la pérdida es aceptable |

### D6 · Tope de tamaño

| opción | qué se acepta | consecuencia |
| --- | --- | --- |
| (a) tope duro y rechazo | archivos hasta N MiB | un archivo legítimamente grande deja de abrirse; hay que elegir N y su mensaje |
| (b) lectura acotada con stream | validación sin cargar todo | cambia la firma de los lectores (hoy reciben `string`) y toca la API pública que consume `game/` |
| (c) sin tope (hoy) | cualquier tamaño | un archivo gigante consume memoria proporcional; el OOM no se recupera (`PlayerFile.cs:367-368`) |

### D7 · `ajustes.json` sin versión

| opción | qué se acepta | consecuencia |
| --- | --- | --- |
| (a) agregar `Version` y rechazar desconocidas | solo la versión declarada | un `.bak` o un archivo de una compilación más nueva deja de abrirse; las preferencias vuelven a fábrica (barato, pero es una pérdida visible) |
| (b) dejar tolerante (hoy) | cualquier archivo con claves conocidas | una clave `Version` futura se ignora en silencio (`GameSettingsStore.cs:15-18`); el formato no puede evolucionar con seguridad |
| (c) tolerante con aviso | cualquier archivo, pero avisando de claves desconocidas | no cambia datos; agrega ruido en cada arranque si el jugador vuelve a una versión anterior |

### D8 · Formatos sin ruta viva

`piezas.json` tiene lector y escritor y ningún llamador de producción (§0.3).
Decidir si se retira (y con él su fila de R20) o se conserva como formato de
intercambio. No cambia datos del jugador, pero sí el conteo de lectores y la
tabla de versiones.

---

## 4. Tabla de cobertura: fallo → prueba actual → hueco

Se separa núcleo (ejecutable por `dotnet test`) de escena (solo con Godot), porque
R32 sigue abierto: nada de `game/` compila a `tests/`
(`Ors.Core.Tests.csproj:18`).

| fallo | prueba actual (núcleo) | prueba actual (escena) | hueco |
| --- | --- | --- | --- |
| truncado | `PersistenceTests.cs:177`; `VesselDesignTests.cs:122`; `SolarSystemLoaderTests.cs:496`; `PartLibraryTests.cs:242`; `KeyBindingsTests.cs:445`; familias de fuzz (`FuzzCorpus.cs:54-55`) | ninguna con texto truncado; 10c usa un vivo corrupto (`SelfTest.Save.cs:808`) | rechazo dedicado de texto truncado para mundo, tutoriales, carrera, mejoras y desafíos; el fuzz no afirma rechazo |
| corrupto | los anteriores + `FuzzSaveGameTests.cs:87`, `:107` | 10c (`SelfTest.Save.cs:808`, `:831`) | corrupción que sigue siendo JSON válido: no hay mecanismo ni prueba |
| vacío | `KeyBindingsTests.cs:856`, `:866`; `PersistenceGuardTests.cs:167`; `GameSettingsTests.cs:95`; `VesselDesignTests.cs:130`; `PartLibraryTests.cs:242` | ninguna | ningún lector prueba un archivo de 0 bytes en disco; el mensaje «está vacío» sólo se alcanza con raíz `null` fuera de teclas y flota |
| gigante | familias `gigante-*` en cada campaña (`FuzzCorpus.cs:58-59`), tope 1 MiB (`:30`) | ninguna | nada mayor a 1 MiB; ningún tope en producción |
| versión desconocida | `PersistenceTests.cs:224`; `PersistenceGuardTests.cs:33`; `FleetSaveTests.cs:616`; `VesselDesignTests.cs:139`; `SolarSystemLoaderTests.cs:504`; `PartLibraryTests.cs:253`; `KeyBindingsTests.cs:409` | ninguna | carrera, mejoras, desafíos y tutoriales sin prueba de rechazo; `ajustes.json` sin control |
| escritura a medias | `PlayerFileTests.cs:91`, `:111`, `:132`, `:307` | — | rama `PlatformNotSupportedException`; permiso denegado de punta a punta; escritura multiarchivo del editor |
| corte a mitad | ninguna | ninguna | todo: `.tmp` huérfano, directorio sin `Flush`, ventana sin archivo vivo |
| dos instancias | ninguna | ninguna | todo: no hay mutex ni prueba; solo el incidente de `CONTRATO-HANDOFF.md:90-98` |
| `.bak` bueno + vivo roto | `PlayerFileBackupTests.cs:68`, `:98`, `:133`, `:172`, `:196`, `:219`, `:240`; `PlayerFileQuarantineTests.cs:69`, `:106`, `:132`, `:161`, `:193` | 10c (`SelfTest.Save.cs:778`), 10d (`SelfTest.Save.cs:881`) | los otros ocho archivos no leen `.bak`; `.bak` de compilación más nueva; falta el veredicto por hash de C2/C4 fuera de `partida.json` |

---

## 5. Resumen medido

| pregunta | respuesta | evidencia |
| --- | --- | --- |
| lectores con recuperación de `.bak` | **4**, todos de `partida.json` | `SaveGame.cs:1432`, `FleetSave.cs:262`, `Main.cs:456`, `GameFlow.cs:350` |
| archivos con lector y sin recuperación | **8** (`diseno`, `sistema`, `piezas`, `teclas`, `carrera`, `mejoras`, `desafios`, `ajustes`) | §0.3 |
| fallos con cobertura de núcleo en **todos** sus lectores afectados | **0**; el más cercano es `.bak` bueno + vivo roto, y sólo en `partida.json` | §4 |
| fallos sin ninguna prueba | **3** (corte a mitad, dos instancias, rama sin reemplazo atómico) | §1.6-1.8 |
| lectores sin prueba de versión dedicada | **4** (carrera, mejoras, desafíos, tutoriales) | §1.5 |
| tope de tamaño en producción | **ninguno** | `PlayerFile.cs:140` y lectores directos |
| árbitro de instancia | **ninguno** | `grep Mutex` en `src/`: 0 |
| generaciones de respaldo | **1** | `PlayerFile.cs:282` |

## Key Learnings

- La recuperación ya no es manual en `partida.json`, pero sigue siéndolo en ocho
  archivos: la puerta del 626 resolvió un archivo y no un contrato, y la matriz
  deja medido cuáles quedan afuera.
- El fuzz no prueba rechazo: admite carga o excepción controlada como resultado
  válido, así que la familia «truncado» no afirma el veredicto de ningún lector, y
  cuatro lectores no tienen ninguna prueba de versión.
- El `.bak` de una sola generación es el punto donde el canario se vuelve
  obligatorio: sin la segunda comparación (C4), «se conservó» describe un estado
  que el jugador ya perdió en el guardado siguiente.
