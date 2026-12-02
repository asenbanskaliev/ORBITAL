# PRE19-P · Inventario de persistencia y recuperación (ítem 618)

Unidad de solo lectura sobre `<repo>-worktrees\ors-pre19-p`, 1/12/2026.
No se ejecutó Godot, ni `dotnet test`, ni se escribió código, pruebas ni
documentos fuera de este archivo. Todas las cifras y líneas salen de leer el
árbol; ninguna se copió de un informe anterior sin verificarla aquí.

Objeto: dejar medido el estado de la persistencia **antes** de C21, con la tabla
que pide `T-C13-03` (`plan-tareas.json:44`: «Tabla de archivo, version actual,
rango aceptado y dueño del lector, con cada fila citando archivo:linea y una
prueba que la sostenga») y el inventario que pide `T-C13-05`
(`plan-tareas.json:68`).

---

## 1. Los once lectores

Los once que cuentan R20 y C13 §3: diez constantes `CurrentVersion` propias más
el sobre de flota, que hereda la versión de la nave. «Decide» es quién decide si
el número que trae el archivo se acepta.

| # | archivo del jugador | lector (`archivo:linea`) | versión | rango aceptado | decide | versión desconocida |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | `partida.json` (una nave) | `SaveGameService.Load` `SaveGame.cs:1014`, control `:1031` | 5 `SaveGame.cs:511` | 1..5 (`FirstSupportedVersion = 1`, `:517`) | **rango** | `SaveGameException` «no soportada (se aceptan de 1 a 5)» `:1033-1034` |
| 2 | `partida.json` (sobre de flota) | `FleetSaveService.FromJson` `FleetSave.cs:159`; forma por estructura `:185`/`:190`; versión por nave `:290`; nave suelta `:350` | hereda 5 | 1..5, por nave | **heredado** | `FleetSaveException` «la version de partida N, no soportada» `:293-296` |
| 3 | `diseno.json` | `VesselDesignStore.FromJson` `VesselDesignStore.cs:188`, control en `Restore` `:90` | 2 `:31` | 1..2 (`:37`) | **rango** | `DesignException` `:92-93` |
| 4 | `sistema.json` | `SolarSystemLoader.FromJson` `SolarSystemLoader.cs:410`/`:413`, control `:235` | 1 `:147` | solo 1 | **igualdad** | `SolarSystemException` `:237-238` |
| 5 | `piezas.json` | `PartLibraryLoader.FromJson` `PartLibraryFile.cs:229`, control `FromFile` `:139` | 1 `:102` | solo 1 | **igualdad** | `PartLibraryException` `:141-142` |
| 6 | `teclas.json` | `KeyBindingsStore.FromJson` `KeyBindingsStore.cs:141`, control `:164` | 1 `KeyBindings.cs:104` | solo 1 | **igualdad** | `KeyBindingsException` `:166-168`; `Load` tolerante devuelve fábrica `:194-198` |
| 7 | `carrera.json` | `CareerState.FromJson` `CareerState.cs:68`, control `:85` | 1 `:36` | solo 1 | **igualdad** | `CareerException` `:87-88` |
| 8 | `mejoras.json` | `CareerUpgrades.FromJson` `CareerUpgrades.cs:92`, control `:111` | 1 `:30` | solo 1 | **igualdad** | `CareerException` `:113-114` |
| 9 | `desafios.json` | `ChallengeProgress.FromJson` `ChallengeProgress.cs:70`, control `:87` | 1 `:36` | solo 1 | **igualdad** | `ChallengeException` `:89-90` |
| 10 | ninguno (bloque `Tutorials` de `partida.json`) | `TutorialProgress.FromJson` `TutorialProgress.cs:59`, control `:76` | 1 `:30` | solo 1 | **igualdad** | `TutorialException` `:78-79`. **Sin archivo propio y sin lector de archivo**: el juego lee tutoriales con `SaveGameService.ReadTutorials` (`SaveGame.cs:944`) |
| 11 | `ajustes.json` | `GameSettingsStore.FromJson` `GameSettingsStore.cs:34`, `Load` `:53` | **1 declarada, nunca escrita** `GameSettings.cs:12` | — | **sin control** | no hay campo `Version` en el archivo: una clave `Version` futura se ignora en silencio y el archivo se acepta tal cual |

Reparto medido: **7 igualdad, 2 rango, 1 heredado, 1 sin control** — el mismo
que C13 §8, verificado línea por línea. La asimetría es la del código:
`SaveGame.cs:465-473` y `VesselDesignStore.cs:25-29` son los únicos dos lectores
que documentan por qué aceptan un número viejo; los otros siete convierten subir
`CurrentVersion` en una invalidación sin retorno.

### 1.1 Lo que la lista de once no cubre

`partida.json` no tiene un lector: tiene **cuatro**, y dos de ellos no miran la
versión.

| lector del mismo archivo | línea | control de versión |
| --- | --- | --- |
| `SaveGameService.Load` (vuelo completo) | `SaveGame.cs:1014` | rango 1..5 `:1031` |
| `FleetSaveService.FromJson` (flota) | `FleetSave.cs:159` | rango por nave `:290` |
| `SaveGameService.ReadWorld` (bloque de mundo) | `SaveGame.cs:843` | **ninguno**: `:843-861` deserializa y devuelve |
| `SaveGameService.ReadTutorials` (bloque de tutoriales) | `SaveGame.cs:944` | **ninguno**: `:944-1004` |

Consecuencia verificable: un `partida.json` con `Version: 6` ya aplicó su mundo
(`Main.cs:229`) y sus tutoriales (`Main.cs:232`) antes de que el vuelo lo
rechace en `Main.cs:241-247`. No hay pérdida de datos, pero el aviso «No se pudo
cargar la partida» convive con un mundo y un tutorial que sí se leyeron.

Dos bloques internos no llevan versión propia: `WorldSave`
(`SaveGame.cs:306`) y `TutorialSave` (`:392`, con solo `CompletedTutorials`).
Subir la versión de `TutorialProgress` (`:30`) no protege nada por esta vía,
porque el formato que viaja es `TutorialSave` y no lo declara. Es B3 de C13
§3-B3, confirmado aquí sobre el código actual.

`piezas.json` tiene lector y escritor pero **ningún llamador de producción**:
`grep PartLibraryLoader` en `game/` no devuelve coincidencias, y el propio
archivo lo declara (`PartLibraryFile.cs:95-97`). Es formato sin ruta viva.

---

## 2. La puerta única de escritura

### 2.1 Quién escribe y por dónde

Doce sitios, todos por `PlayerFile.Write`. Ningún `File.WriteAllText`,
`FileStream` ni `File.Move` de producción fuera de la puerta: las seis
coincidencias de `File.Move`, `FileStream` y `StreamWriter` en `src/Ors.Core`
están todas en `PlayerFile.cs:83-131`, y `game/Scripts` no tiene ninguna.

| # | escritor | línea | archivo |
| --- | --- | --- | --- |
| 1 | `SaveGameService.Save` | `SaveGame.cs:1010` | `partida.json` |
| 2 | `FleetSaveService.Save` | `FleetSave.cs:245` | `partida.json` (sobre) |
| 3 | `VesselDesignStore.Save` | `VesselDesignStore.cs:210` | `diseno.json` |
| 4 | `SolarSystemLoader.Save` | `SolarSystemLoader.cs:437` | `sistema.json` |
| 5 | `GameSettingsStore.Save` | `GameSettingsStore.cs:30` | `ajustes.json` |
| 6 | `KeyBindingsStore.Save` | `KeyBindingsStore.cs:179` | `teclas.json` |
| 7 | `PartLibraryLoader.Save` | `PartLibraryFile.cs:252` | `piezas.json` |
| 8 | `Main.SaveChallengeProgress` | `Main.cs:4327` | `desafios.json` |
| 9 | `Main.SaveCareer` (al cobrar) | `Main.cs:4365` | `carrera.json` |
| 10 | `Editor.SaveCareer` | `Editor.cs:2082` | `carrera.json` |
| 11 | `Editor.SaveChallenges` | `Editor.cs:2162` | `desafios.json` |
| 12 | `Editor.WriteUpgrades` | `Editor.cs:2184` | `mejoras.json` |

La decisión de **formato** de `partida.json` ya vive en el núcleo:
`SaveSlotService.WritesFleetEnvelope` (`SaveSlotService.cs:26-27`, frontera
`Count > 1`) y `Save` (`:33-49`); la escena solo la invoca (`Main.cs:2234`). El
hallazgo C1 de C13 y la rama de formato quedaron cerrados.

### 2.2 Qué garantiza hoy

1. **La ruta viva no se abre para escritura.** Se escribe un temporal del mismo
   directorio (`PlayerFile.cs:62`), con `FileOptions.WriteThrough` y
   `Flush(flushToDisk: true)` (`:83-94`).
2. **O queda el archivo nuevo o queda el anterior.** `File.Replace` con respaldo
   (`:112`); sin archivo previo, `File.Move` (`:104-107`).
3. **La versión anterior sobrevive un guardado.** `nombre.json.bak` (`:39`),
   probado por los siete escritores del núcleo en
   `PlayerFileTests.TodosLosEscritoresDelNucleo_DejanRespaldoDeLaVersionAnterior`
   (`PlayerFileTests.cs:180`), y por tres de los cinco escritores de `game/` en
   `--editor-test` (`Editor.cs:1117-1119`).
4. **Un fallo no deja el archivo a medias**: el temporal se descarta y la
   excepción sale (`:64-73`), con dos pruebas de camino
   (`PlayerFileTests.cs:111` y `:132`).
5. **Los bytes no cambian de codificación**: UTF-8 sin BOM, comparado byte a
   byte contra `File.WriteAllText` (`PlayerFileTests.cs:158-172`).
6. **Sobrevive a subir la versión del formato**: la reproducción de B1 deja el
   `carrera.json` viejo entero en el `.bak` (`PlayerFileTests.cs:262-304`).

### 2.3 Qué no garantiza

| hueco | evidencia | consecuencia |
| --- | --- | --- |
| **Temporal de nombre fijo** | `PlayerFile.cs:42` (`.tmp`), `:62` (`target + TempSuffix`) | Dos escritores sobre el mismo archivo comparten el temporal. El que cierra primero puede intercambiar el contenido del otro: el archivo final es el de una instancia y la otra no recibe error |
| **`FileShare.None` dura solo la escritura del temporal** | `PlayerFile.cs:87` | No hay mutex, ni archivo de bloqueo (`grep Mutex` en `src/`: 0). No hay arbitraje entre instancias en ningún punto del camino |
| **Respaldo de una sola generación** | `PlayerFile.cs:112` | El `.bak` se sobrescribe en cada guardado: dos guardados seguidos y la versión buena de antes del incidente ya no está |
| **El primer guardado no deja respaldo** | `PlayerFileTests.cs:77-88` | Instalar, jugar y que se corte en el primer guardado = sin copia |
| **Ningún lector abre el `.bak`** | `PlayerFile.BackupSuffix` solo aparece en `PlayerFile.cs:39`, `Editor.cs:1117-1119` y `:1247`, `SelfTest.Save.cs:582` y las pruebas | La recuperación es manual: renombrar a mano |
| **La rama sin reemplazo atómico no se ejecuta en ninguna prueba** | `PlayerFile.cs:114-134`; no hay prueba con `PlatformNotSupportedException` | La mitad de la garantía del punto 2 está sin ejercer; no hay evidencia en ninguna dirección porque la rama nunca corrió |
| **No se fuerza el directorio a disco** | `PlayerFile.cs:94` fuerza el contenido; no hay `Flush` del directorio | El corte de energía después del intercambio no está verificado por ninguna prueba |
| **Escritura multiarchivo no es atómica** | `Editor.cs:2082`, `:2162`, `:2184` son tres llamadas | Un corte entre la segunda y la tercera deja carrera y desafíos avanzados con mejoras viejas |
| **`GameSettingsStore.Load` solo atrapa `IOException`** | `GameSettingsStore.cs:64` | `UnauthorizedAccessException` sale de la propiedad `GameFlow.Settings` (`GameFlow.cs:169`) durante el arranque. Ninguna prueba lo cubre |

### 2.4 Qué falta para una recuperación automática

No se decide acá; se enumera lo que hoy no existe, sin elegir forma.

1. **Un lector de respaldo**: envolver cada `FromJson` en un intento
   `path` → `path + ".bak"` con los mismos validadores. Hoy no hay ninguna
   llamada así.
2. **Una política de anuncio**: la recuperación puede ser silenciosa o avisada;
   los cuatro llamadores de arranque ya tienen canal de aviso
   (`Main.cs:325-350`).
3. **Reescritura del archivo recuperado**: si se carga el `.bak` y no se
   reescribe, el siguiente guardado pisa el `.bak` con el archivo corrupto y la
   copia buena se pierde en el mismo movimiento.
4. **Un destino para el `.tmp` huérfano**: tras un corte queda
   `nombre.json.tmp`; ningún camino de arranque lo mira ni lo borra.
5. **Arbitraje de instancia única** o temporal de nombre único, por el punto
   2.3.
6. **Pruebas**: archivo vivo corrupto + `.bak` válido → carga; vivo corrupto +
   `.bak` corrupto → error original, no enmascarado; vivo corrupto sin `.bak` →
   comportamiento de hoy.
7. **Aviso de diseño**: un `.bak` escrito por una compilación **más nueva**
   también es rechazado por los siete lectores de igualdad. La recuperación
   automática hereda la asimetría de R20 y no la resuelve.

---

## 3. R20 y R32

### 3.1 R20 — versiones sin política común

**Definición real** (`matriz-riesgos.csv:21`), en dos mitades que no se pueden
separar:

- *Regla*: «Cada archivo declara su version y su rango aceptado; subir el
  formato no rompe archivos viejos».
- *Riesgo*: «Nueve archivos con version propia y ninguna politica comun».
- *Hueco*: «No hay una tabla unica de archivo; version y rango; cada lector
  decide por su cuenta».

Medido: la cifra es **once**, no nueve (tabla §1), y la regla se cumple en dos
archivos de once. Subir `CurrentVersion` en los otros siete **rompe el archivo
viejo por diseño**, con dos consecuencias ya reproducidas en el código:

- **Pérdida propia** (B1): `carrera.json` v1 rechazado → `CareerRules.NewCareer`
  (`Main.cs:720-725`) → el primer aterrizaje lo reescribe (`Main.cs:4365`)
  mientras `mejoras.json` v1 se sigue leyendo sobre la carrera nueva
  (`Main.cs:734`).
- **Pérdida ajena** (B2): subir `sistema.json` deja `partida.json` apuntando a un
  cuerpo que ya no existe (`SaveGame.cs:1037-1038`).

**Qué mediría C21.** Una tabla como esta es el documento; la medición tiene que
ser ejecutable, o no cierra la regla:

1. Por cada uno de los once lectores, los tres bordes: `FirstSupportedVersion`
   aceptado, `CurrentVersion` aceptado, `CurrentVersion + 1` rechazado **con su
   mensaje exacto** y `0` rechazado. Medido hoy:

   | lector | techo rechazado | piso aceptado | `CurrentVersion` aceptada |
   | --- | --- | --- | --- |
   | `SaveGame` | **no dedicado**: solo la familia `version-futura` del fuzz (`FuzzSaveGameTests.cs:80`), que no afirma el rechazo | `ResourceSaveTests.cs:68` (v1) | `SaveVersionTests.cs:131`, `:164` |
   | `VesselDesign` | `VesselDesignTests.cs:139` (99), `VersionDatosPorPiezaTests.cs:163` (3) | `VersionDatosPorPiezaTests.cs:163` (v1) | `VersionDatosPorPiezaTests.cs:209` |
   | `FleetSave` | `FleetSaveTests.cs:616` (6 y 0) | `FleetSaveTests.cs:577` | `FleetSaveTests.cs:73-79` |
   | `SolarSystemLoader` | `SolarSystemLoaderTests.cs:504` (9) | **no** | **no** |
   | `PartLibraryLoader` | `PartLibraryTests.cs:253` (9) | **no** | **no** |
   | `KeyBindings` | `KeyBindingsTests.cs:409` (99) | **no** | `KeyBindingsTests.cs:400` |
   | `CareerState` | indirecto: `PlayerFileTests.cs:278-282` (v2) | **no** | **no** |
   | `CareerUpgrades` | **no** | **no** | **no** |
   | `ChallengeProgress` | **no** | **no** | `ChallengeTests.cs:354` |
   | `TutorialProgress` | **no** | **no** | `TutorialTests.cs:220` (ida y vuelta) |
   | `GameSettings` | no aplica: el archivo no lleva versión | — | — |

   El borde inferior (`0`) solo está afirmado para `SaveGame`
   (`PersistenceGuardTests.cs:33`) y `FleetSave` (`FleetSaveTests.cs:616`).
2. Una prueba por escritor de que el archivo escrito declara
   `CurrentVersion` (hay para partida `SaveVersionTests.cs:164`, teclas
   `KeyBindingsTests.cs:400`, desafíos `ChallengeTests.cs:354`; faltan carrera,
   mejoras, sistema y diseño).
3. El límite honesto: las campañas de fuzzing **no** afirman el rechazo por
   versión. `FuzzCorpus.Campaign` acepta como resultado válido tanto «carga»
   como «lanza» (`FuzzCorpus.cs:47-75`), así que la familia `version-futura`
   (`FuzzCareerTests.cs:54`, `FuzzChallengeProgressTests.cs:93`,
   `FuzzSaveGameTests.cs:80`) pasa aunque el lector empiece a aceptar la versión
   futura. C21 no puede contar el fuzz como cobertura de política.

**Decisión del propietario, sin decidir.** Dos doctrinas incompatibles y ninguna
es un error de código:

- **(a)** Unificar en la doctrina de `SaveGame` (`SaveGame.cs:465-473`,
  `:505-509`): rango con piso inmóvil, y subir versión obliga a que el lector
  nuevo siga abriendo el archivo viejo.
- **(b)** Unificar en la doctrina de igualdad: cada subida es una rotura
  declarada y la recuperación es el `.bak` (que hoy es manual).
- **(c)** Dejarlo por archivo y exigir solo que la tabla exista y que cada
  lector tenga sus tres bordes probados.

Cambian el contrato de datos del jugador (qué archivos dejan de abrirse al
actualizar), así que la elección no es de esta unidad.

### 3.2 R32 — `game/` sin prueba ejecutable por `dotnet test`

**Definición real** (`matriz-riesgos.csv:33`):

- *Regla*: «El bucle de Godot solo traduce entrada a pedidos del simulador; el
  estado de vuelo vive en Ors.Core».
- *Riesgo*: «26 179 lineas sin una sola prueba ejecutable por dotnet test».
- *Hueco*: «No existe proyecto de pruebas para Ors.Game; no hay CI que lo
  ejecute».

Medido en este árbol: la regla es **más estrecha que el riesgo**. El bucle de
entrada sí es traducción, pero la persistencia de `game/` no lo es: decide
formato, decide respaldo, decide degradación. `Ors.Core.Tests.csproj:18`
referencia solo `src/Ors.Core`, así que nada de `game/` compila a `tests/`
literalmente. Conteo propio de `game/Scripts/*.cs` (líneas no vacías): **27 064
en 37 archivos**, de las cuales **13 959 en los 15 `SelfTest.*`** y **13 105 en
22 archivos de producción**. Contra C13 §2-A5, el total creció (26 179 → 27 064),
la porción de autotests bajó (15 458 → 13 959) y la superficie ciega real bajó
(14 732 → 13 105); el CSV sigue publicando 26 179.

Superficie de persistencia que vive en `game/` y no tiene prueba de núcleo:

| decisión | línea | ¿lógica pura? |
| --- | --- | --- |
| degradar carrera y mejoras con aviso | `Main.cs:703-743` | sí: recibe rutas, no toca Godot |
| degradar desafíos | `Main.cs:4295-4316` | sí |
| escribir desafíos sin tirar el guardado | `Main.cs:4323-4333` | parcial: la escritura sí; el aviso sale por `_hud` |
| rama guardar/cargar de la tabla de teclas | `Main.cs:2226-2293` | sí, salvo `Key` de Godot |
| elegir mundo al continuar | `Main.cs:414-444` | sí |
| leer el sistema propio con degradación | `Main.cs:496-514` | sí |
| cargar `diseno.json` con aviso | `Editor.cs:2694-2720` | sí |
| degradar mejoras en el editor | `Editor.cs:2095-2105` | sí |

Cuatro de las ocho son `internal static` (`Main.cs:414`, `:496`, `:703`, `:2205`)
y las otras cuatro son `private` (`Main.cs:4295`, `:4323`, `Editor.cs:2694`,
`Editor.cs:2095`). **No hay `InternalsVisibleTo`** en ningún `.csproj` del árbol
(`grep`: 0), así que ninguna es alcanzable desde un proyecto de pruebas nuevo sin
abrir la visibilidad. `game/Ors.Game.csproj:1` es `Godot.NET.Sdk/4.7.2`.

**Qué mediría C21.** Exactamente lo que pide `plan-tareas.json:68`: no «cuánta
cobertura falta», sino **qué parte se puede mover a `Ors.Core` con prueba y qué
parte solo se puede probar con Godot, con el costo de cada camino**. Para este
frente la medición es concreta: las ocho filas de la tabla de arriba, cuántas
dependen de tipos de Godot (`Key` en una, el HUD en otra), y cuánto cuesta cada
uno de los tres cierres.

**Decisión del propietario, sin decidir.**

- **(a)** Proyecto `Ors.Game.Tests` con `Godot.NET.Sdk/4.7.2` y
  `InternalsVisibleTo`: prueba las ocho sin motor, pero mete el SDK de Godot en
  la suite y en el CI.
- **(b)** Mover a `Ors.Core` las decisiones puras (`LoadCareerProgress`,
  `LoadChallengeProgress`, `WorldForStart`, `LoadSolarSystem`) y probarlas
  donde ya se prueba todo: cierra R32 para la persistencia y deja `game/` como
  cableado, pero cambia API pública que `game/` consume (el contrato de
  `CONTRATO-HANDOFF.md:45-50` lo marca como motivo de consulta).
- **(c)** Aceptar que la persistencia de `game/` se pruebe solo en escena, y
  pagarlo con la regla de una escena por vez (§5).

Cambian quién es dueño de la decisión de degradación y el costo de la
verificación completa; no es una elección de esta unidad.

---

## 4. Recuperación tras fallo

Qué camino existe hoy, y qué prueba lo cubre. «No existe» es literal: no hay
prueba, no hay código.

| fallo | camino que existe | prueba que lo cubre |
| --- | --- | --- |
| **Archivo corrupto o truncado, `partida.json`** | el lector lanza; F9 devuelve motivo (`Main.cs:2283-2287`); el arranque cae a `DemoRocket.Build` (`Main.cs:252`) | núcleo: `FuzzCorpus.cs:54-57` (familias `truncado`, `corrupto`) sobre `SaveGameService.Load` (`FuzzSaveGameTests.cs:87-98`). Escena: `SelfTest.Save.cs:331-348` (texto que no es JSON + sobre sin naves) |
| **Archivo corrupto, `carrera.json` / `mejoras.json`** | carrera nueva con aviso (`Main.cs:716-725`); mejoras descartadas con aviso (`Main.cs:732-740`) | núcleo: fuzz (`FuzzCareerTests.cs:53-56`, familias `truncado` y `raiz-lista`). La degradación **vive en `game/`**: sin prueba |
| **Archivo corrupto, `desafios.json`** | progreso vacío con aviso (`Main.cs:4307-4311`) | núcleo: fuzz (`FuzzChallengeProgressTests.cs:92-95`). Degradación: sin prueba |
| **Archivo corrupto, `teclas.json`** | `FromJson` rechaza; `Load` devuelve fábrica (`KeyBindingsStore.cs:194-198`) | `KeyBindingsTests.cs:423`; `FuzzKeyBindingsTests.cs:73` |
| **Archivo corrupto, `sistema.json`** | sistema de fábrica con aviso (`Main.cs:509-513`) | `SolarSystemLoaderTests.cs:496`; `FuzzSolarSystemTests.cs:139` |
| **Archivo corrupto, `ajustes.json`** | nunca lanza: fábrica (`GameSettingsStore.cs:41-49`) | `GameSettingsTests.cs:95`; `FuzzGameSettingsTests.cs:46` |
| **Archivo corrupto, `diseno.json`** | editor avisa y sigue (`Editor.cs:2715-2720`) | `VesselDesignTests.cs:139`; `FuzzVesselDesignTests.cs:70`. El aviso del editor: sin prueba |
| **Escritura a medias (temporal)** | la ruta viva no se abre; el temporal se descarta (`PlayerFile.cs:64-73`) | `PlayerFileTests.cs:111-129` (temporal ocupado) y `:132-150` (intercambio fallido) |
| **Temporal huérfano de un corte** | **ninguno**: nadie lo borra ni lo adopta | **no existe** |
| **Corte de energía durante la escritura** | el contenido se fuerza a disco antes del intercambio (`PlayerFile.cs:94`); el directorio no | **no existe**: las dos pruebas de arriba son sondas de fallo, no de corte |
| **Dos instancias a la vez** | **ninguno**: sin mutex, sin bloqueo, temporal de nombre fijo (`PlayerFile.cs:62`) | **no existe**. Solo el registro del incidente real (`CONTRATO-HANDOFF.md:90-98`: «se perdieron `partida.json` y `desafios.json` del jugador») |
| **Disco lleno o permisos al escribir** | la excepción sale y el llamador avisa (`Main.cs:2239-2242`, `Editor.cs:2084-2087`, `Main.cs:4329-4332`) | **no existe** prueba de escritura denegada de punta a punta (solo el temporal ocupado) |
| **`ajustes.json` ilegible por permisos** | `Load` no atrapa `UnauthorizedAccessException` (`GameSettingsStore.cs:64`) | **no existe** |

### 4.1 La única prueba que cubre recuperación de datos

`PlayerFileTests.Carrera_QueLaCompilacionNoEntiende_DejaRecuperableElArchivoAnterior`
(`PlayerFileTests.cs:262`) es la única prueba del árbol que mide que un archivo
rechazado sobrevive. Lo que afirma, literal:

`csharp
278:        PlayerFile.Write(path, versionQueNadieEntiende);
286:        PlayerFile.Write(path, CareerRules.NewCareer.ToJson);
297:        string backup = path + PlayerFile.BackupSuffix;
298:        Assert.True(
299:            System.IO.File.Exists(backup),
300:            "el saldo y los desbloqueos de la carrera anterior se perdieron sin respaldo");
301:        Assert.Equal(previous, System.IO.File.ReadAllBytes(backup));
302:        Assert.Contains("\"Funds\": 4321.0", System.IO.File.ReadAllText(backup));
`

Y lo que **no** afirma: que el juego vuelva a abrir el `.bak`. El comentario de
`:293-296` lo dice explícito: «No se relee con `CareerState.FromJson` porque es,
justamente, el archivo que esta compilación no sabe leer».

### 4.2 Los dos caminos de escritura, en una frase cada uno

- **Camino atómico** (`File.Replace`): o queda el nuevo, o queda el anterior;
  el anterior en `.bak`. Ejercido por toda la suite y por las escenas.
- **Camino sin reemplazo atómico** (`PlayerFile.cs:114-134`): aparta el anterior
  al respaldo y mueve el temporal; si el segundo movimiento falla, restituye.
  **Ninguna prueba ejecuta estas 21 líneas.**

---

## 5. Aislamiento de los archivos del jugador

### 5.1 Las pruebas de núcleo no tocan la carpeta del jugador

Se sostiene en tres hechos verificables:

1. `Ors.Core.Tests` referencia **solo** `src/Ors.Core`
   (`Ors.Core.Tests.csproj:18`), así que no existe en la suite ninguna ruta
   `%APPDATA%`.
2. `grep` de `GetFolderPath|ApplicationData|APPDATA|app_userdata` sobre
   `tests/Ors.Core.Tests`: **0 coincidencias**.
3. Todo archivo se escribe en un directorio temporal propio y se borra en
   `Dispose` o `finally`: `PlayerFileTests.cs:30-56` (`Scratch`),
   `SolarSystemLoaderTests.cs:515`, y el corpus de fuzz declara que «ninguna
   campaña lee ni escribe el disco del jugador» (`FuzzCorpus.cs:10-12`).

### 5.2 Las escenas sí, y hay que saber cuáles

`GameFlow.UserDataDir` (`GameFlow.cs:57`) apunta a `OS.GetUserDataDir` salvo
que una prueba lo redirija (`:65`). **Solo `--hub-test` lo redirige**
(`SelfTest.Hub.cs:72`, restitución en `:78`, y restaura los tres archivos
originales en `:300`).

| escena | toca el archivo real del jugador | cómo |
| --- | --- | --- |
| `--screens-test` | **sí**: `ajustes.json`, `teclas.json`, `sistema.json` | respalda el texto y lo restituye en `finally` (`SelfTest.Screens.cs:40-42`/`:146`; `:690-692`/`:778-785`; `:1899-1901`/`:1974`). En el medio llama a `GameFlow.SaveSettings` (`:526`) y a `KeyMap.Save` (`:699` para el snapshot, y el panel guarda al atar) |
| `--hub-test` | no (redirigido) | `SelfTest.Hub.cs:72` |
| `--save-test` | no | carpeta propia en `%TEMP%` (`SelfTest.Save.cs:177-184`); `:571`, `:774` y `:1034` declaran que la partida del jugador no se toca |
| `--editor-test` | no | carpeta propia (`Editor.cs:997-1002`), borrada en `finally` (`:1155-1158`) |
| `--world-test`, `--fleet-test`, `--flight-test` | no | rutas propias por parámetro |
| arranque normal de `Main` | **lee** (`Main.cs:229-232`); `--screens-test` construye `Main` fuera del árbol (`InstallSettingsSources`, `Main.cs:549`) | no escribe |

### 5.3 Los tres riesgos reales de esa frontera

1. **La restitución es `File.WriteAllText`, no la puerta**
   (`SelfTest.Screens.cs:146`, `:780`, `:1974`; `SelfTest.Hub.cs:300`). Si el
   proceso muere durante la restitución, el archivo del jugador queda truncado
   —exactamente el fallo que `PlayerFile` existe para evitar— y sin `.bak`
   válido, porque el `.bak` ya lo escribió el propio test.
2. **El `.bak` del jugador queda con datos de la prueba.** Secuencia real en
   `ajustes.json`: el test lee la referencia a memoria, `SaveSettings` lo manda a
   `.bak` (bien), los guardados siguientes desplazan el `.bak` a valores
   sembrados, y la restitución deja vivo = original pero `.bak` = valor de la
   prueba. La única copia de recuperación del jugador desaparece en el mismo
   acto que la restitución.
3. **`--screens-test` calcula la ruta con `OS.GetUserDataDir` directo**
   (`SelfTest.Screens.cs:40`) y no con `GameFlow.UserDataDir`, así que es el
   único punto que ignoraría una redirección futura.

A eso se suma lo que ya está escrito en el contrato: todos los worktrees
comparten `%APPDATA%\Godot\app_userdata\Orbital Rocket Simulator` y dos escenas
en paralelo se pisan `ajustes.json`, `partida.json`, `desafios.json` y
`carrera.json`; el 01/12/2026 se perdieron dos de esos archivos por esa
superposición (`CONTRATO-HANDOFF.md:90-98`).

---

## 6. Resumen medido

| pregunta | respuesta |
| --- | --- |
| lectores con política de versión | 11: 7 igualdad, 2 rango, 1 heredado, 1 sin control |
| lectores de `partida.json` | 4, de los cuales 2 no miran la versión |
| archivos con lector pero sin llamador | 1 (`piezas.json`) |
| sitios de escritura | 12, todos por `PlayerFile.Write` |
| escritores cuyo respaldo se afirma | 10: los 7 del núcleo (`PlayerFileTests.cs:180`) y los 3 del editor (`Editor.cs:1117-1119`); los 2 de `Main` usan la misma puerta pero su respaldo no se afirma en ninguna prueba |
| lectores que abren el `.bak` | 0 |
| degradación de archivos ilegibles con prueba | 0 de 4 llamadores de `game/` (`Main.cs:703`, `Main.cs:4295`, `Editor.cs:2694`, `Editor.cs:2095`); el núcleo sí prueba el rechazo de cada lector |
| fallos de concurrencia con prueba | 0 |

## Key Learnings

- La política de versión no se puede unificar por decreto técnico: siete
  lectores rechazan por igualdad y dos por rango, y esa diferencia decide qué
  archivos del jugador dejan de abrirse al actualizar. Es una decisión de
  producto, no un defecto que se corrige de paso.
- La puerta de escritura resolvió el archivo truncado y no la pérdida de la
  copia: el `.bak` existe, es de una sola generación y ningún lector lo abre.
  Sin lector de respaldo, «recuperable» sigue significando «a mano».
- El aislamiento de las pruebas es real en el núcleo y frágil en la escena: el
  único test que escribe los archivos del jugador los restituye sin la puerta y
  deja el `.bak` con datos de la prueba.
