# Pruebas dientes de 724 — las tres ventanas de `PlayerFile`

Ítem 724. La revisión adversarial C21-R (`analisis/c21/C21-R-ADVERSARIAL.md`)
midió tres requisitos que caían y los tres viven en
`src/Ors.Core/Persistence/PlayerFile.cs`, por eso son una unidad:

- **R1**, la ventana TOCTOU: `bak_es_el_roto=True` en 5 de 5 rondas entre
  `ChangedOutsideTheGate` y `File.Replace`, y `mismo_cerrojo=False` para dos
  nombres del mismo archivo (§1.2 y §3.3).
- **R4**, el éxito sin los bytes: `exito_sin_los_bytes=3` de 4 guardados
  exitosos (§4).
- **R5**, la copia que muere en el segundo guardado:
  `C4_copia_sana_sostenida=NINGUN ARTEFACTO` en 12 de 12 (§5).

Las cuatro pruebas viven en `tests/Ors.Core.Tests/PlayerFileWindowTests.cs`
(`R1_ElVivoNoCambiaEntreLaValidacionYLaRotacion:68`,
`R1_ElCerrojoEsElMismoParaDosNombresDelMismoArchivo:127`,
`R4_ElGuardadoNoInformaExitoSiLosBytesYaNoEstan:147`,
`R5_LaCopiaQueRescatoAlJugador_SobreviveAlSegundoGuardado:191`).

## Los tres rojos, antes de la corrección

Los cuatro casos, contra el árbol sin tocar (los ganchos eran no-ops y
`WriteLockName` ya era `internal`; ninguno de esos dos cambios de visibilidad
corrige nada):

`text
dotnet test <repo>-worktrees\ors-r1-r4-r5\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~PlayerFileWindowTests"
  Con error Ors.Core.Tests.PlayerFileWindowTests.R1_ElCerrojoEsElMismoParaDosNombresDelMismoArchivo [121 ms]
   Assert.Equal Failure: Strings differ
Expected: "Ors.PlayerFile.3DD2941D4C8BED805BFCE6D67C"···
Actual:   "Ors.PlayerFile.2A782A4D9EA8D16038867B4B1A"···
  Con error Ors.Core.Tests.PlayerFileWindowTests.R1_ElVivoNoCambiaEntreLaValidacionYLaRotacion [30 ms]
   un escritor ajeno cambio el archivo vivo entre la validacion y la rotacion
  Con error Ors.Core.Tests.PlayerFileWindowTests.R4_ElGuardadoNoInformaExitoSiLosBytesYaNoEstan [10 ms]
   el archivo vivo cambio entre la lectura de vuelta y el retorno con exito
  Con error Ors.Core.Tests.PlayerFileWindowTests.R5_LaCopiaQueRescatoAlJugador_SobreviveAlSegundoGuardado [19 ms]
   la copia que rescato al jugador no quedo en ningun artefacto
  Con error! - Con error:     4, Superado:     0, Omitido:     0, Total:     4, Duración: 180 ms - Ors.Core.Tests.dll (net8.0)
`

Ese bloque es la primera corrida, tal cual. Después la prueba de R1 se reordenó
para que el oráculo sea el contenido del `.bak` —el literal del informe— y la
fila 1 de la tabla muestra el rojo con ese orden.

## La forma del cierre

1. **R1, la ventana.** El vivo se abre una sola vez al entrar en `Write`
   (`PlayerFile.cs:408`) con `FileShare.Read | FileShare.Delete`: niega la
   escritura ajena y deja que la puerta misma lo renombre. El handle se sostiene
   hasta que la rotación termina y recién se cierra en el `finally`
   (`PlayerFile.cs:462-467`), así que lo que `File.Replace` mueve al `.bak` es lo
   que se validó, no lo que haya en la ruta en ese instante. La lectura de
   validación sale del mismo handle (`LiveFile`, `PlayerFile.cs:649`).
2. **R1, el cerrojo.** La clave sale de `WriteLockKey` (`PlayerFile.cs:555`):
   resuelve el enlace del archivo y los junctions de todos los directorios
   (`RealDirectory`, `PlayerFile.cs:584`) antes de hashear. Dos nombres del mismo
   archivo piden el mismo mutex.
3. **R4, el retorno.** `EnsureLiveComplete` (`PlayerFile.cs:883`) devuelve el
   handle abierto con el mismo permiso, y `Write` lo sostiene hasta retornar
   (`PlayerFile.cs:443` y el `finally`). Un truncador externo queda negado desde
   la publicación hasta después de la verificación.
4. **R5, la copia rescatada.** La recuperación copia el respaldo que acaba de
   entregar a `nombre.json.bak.1` (`PreserveRescuedCopy`, `PlayerFile.cs:1022`),
   una generación que la rotación no toca. `.bak` sigue siendo la versión
   inmediatamente anterior.

No se cambió el formato de ningún archivo: `nombre.json` conserva su JSON y sus
bytes, y el artefacto nuevo es un sidecar con el mismo texto.

## Mutación

| # | unidad | archivo | suite | prueba | mutación | rojo observado | restitución | veredicto |
|---|---|---|---|---|---|---|---|---|
| 1 | 724 (R1) | `src/Ors.Core/Persistence/PlayerFile.cs:408` | PlayerFileWindowTests | `R1_ElVivoNoCambiaEntreLaValidacionYLaRotacion` | se suelta el handle justo después de decidir la cuarentena: `live.Dispose;` tras `apartarDanado` | FALLA en `PlayerFileWindowTests.cs:108`: `Assert.Equal Failure: Strings differ` / `Expected: "version dos"` / `Actual: "{ roto"` — el `.bak` queda con los bytes del ajeno | se quita la línea y la suite completa vuelve a 1276 en verde | muerde |
| 2 | 724 (R1) | `src/Ors.Core/Persistence/PlayerFile.cs:555` | PlayerFileWindowTests | `R1_ElCerrojoEsElMismoParaDosNombresDelMismoArchivo` | `WriteLockKey` deja de resolver el junction: `Path.Combine(Path.GetDirectoryName(full), Path.GetFileName(full))` en lugar de `RealDirectory` | FALLA en `PlayerFileWindowTests.cs:134`: `Assert.Equal Failure: Strings differ` / `Expected: "Ors.PlayerFile.2B5C437EFFC4558EB7439CFED8"···` / `Actual:   "Ors.PlayerFile.AB73F9776EBF893006251DA199"···` | se restituye `RealDirectory` y vuelve a verde | muerde |
| 3 | 724 (R4) | `src/Ors.Core/Persistence/PlayerFile.cs:443` | PlayerFileWindowTests | `R4_ElGuardadoNoInformaExitoSiLosBytesYaNoEstan` | se suelta el handle de la verificación enseguida: `published.Dispose;` después de `EnsureLiveComplete` | FALLA en `PlayerFileWindowTests.cs:177`: `el archivo vivo cambio entre la lectura de vuelta y el retorno con exito` | se quita la línea y vuelve a verde | muerde |
| 4 | 724 (R5) | `src/Ors.Core/Persistence/PlayerFile.cs:359` | PlayerFileWindowTests | `R5_LaCopiaQueRescatoAlJugador_SobreviveAlSegundoGuardado` | se quita `PreserveRescuedCopy(target, backupText);` de la rama de recuperación | FALLA en `PlayerFileWindowTests.cs:207`: `la copia que rescato al jugador no quedo en ningun artefacto` | se restituye la llamada y vuelve a verde | muerde |

## Recuento

| veredicto | mutaciones | filas |
|---|---:|---:|
| detectadas (al menos un rojo observado) | 4 | 4 |
| supervivientes | 0 | 0 |
| inválidas (no compilan o rompen el arnés) | 0 | 0 |
| **total** | **4** | **4** |

R1 lleva dos filas porque el informe midió dos defectos distintos en el mismo
requisito: la ventana y la clave del cerrojo. Cada uno tiene su mutación y su rojo.

## Lo que estas pruebas no pueden morder

- **El alcance del cerrojo más allá del junction.** La clave resuelve enlaces y
  junctions; un enlace duro o un nombre corto 8.3 del mismo archivo seguirían
  pidiendo dos cerrojos. No se midió: el caso del informe era el junction.
- **La pérdida a través del alias.** Lo que se prueba es la igualdad de la clave;
  la carrera de dos procesos por dos nombres distintos no se reprodujo (el propio
  C21-R declara que tampoco la midió, §3.3).
- **La cuarentena que se pisa** (`adv6-danado`, §1.3): el `.danado` sigue siendo
  uno solo y la segunda cuarentena borra la primera. Es otro hallazgo del
  informe, fuera de las tres ventanas de este ítem.
- **La durabilidad del renombre** frente a un corte de energía: límite del
  sistema, ya declarado en §6.2 del C21-R.
- **El límite de 1 MiB en el arnés del revisor**: su reproducción de R1 usaba
  8 MiB y el guardado terminaba en `IOException` por `ReadAllTextLimited`. Las
  pruebas de acá usan contenidos chicos, así que miden la ventana sin ese ruido.

## Evidencia literal

Suite nueva, en verde:

`text
dotnet test <repo>-worktrees\ors-r1-r4-r5\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~PlayerFileWindowTests"
  Correctas! - Con error:     0, Superado:     4, Omitido:     0, Total:     4, Duración: 102 ms - Ors.Core.Tests.dll (net8.0)
`

Los cuatro requisitos que ya sostenían, juntos (62 casos de `PlayerFile`):

`text
dotnet test <repo>-worktrees\ors-r1-r4-r5\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~PlayerFile"
  Correctas! - Con error:     0, Superado:    62, Omitido:     0, Total:    62, Duración: 2 s - Ors.Core.Tests.dll (net8.0)
`

Suite completa del núcleo:

`text
dotnet test <repo>-worktrees\ors-r1-r4-r5\tests\Ors.Core.Tests\Ors.Core.Tests.csproj
  Correctas! - Con error:     0, Superado:  1276, Omitido:     0, Total:  1276, Duración: 6 s - Ors.Core.Tests.dll (net8.0)
`

Las cuatro pruebas de esta unidad están dentro de esos 1276.
