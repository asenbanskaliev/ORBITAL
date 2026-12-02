# Dientes de 725 — dos validadores que devolvían fábrica desde un documento vacío

Ítem 725. El hallazgo es del `C21-R` (`analisis/c21/C21-R-ADVERSARIAL.md:160-180`, requisito
2, mitad «b»): el `709` cerró los ocho lectores para el texto que **lanza**, pero dos
validadores siguen aceptando un documento **sintácticamente válido y sin contenido**,
deserializan a fábrica y la puerta no abre el `.bak` que tiene los datos del jugador. El
revisor lo midió así:

`text
[adv2-fabrica/ajustes] vivo={} (JSON valido, sin campos) +.bak con volumen 0.25
  lectura=volumen=0.8 fromBackup=False
[adv2-fabrica/teclas] vivo={"Version":1} (JSON valido, sin filas) +.bak con ZoomIn='1'
  lectura=zoom='Equal' fabrica='Equal' fromBackup=False
`

Es el defecto del `630` con otra cara: la forma del validador, no la falta de lector.

## Qué cambió, con su línea

| archivo | antes | después |
|---|---|---|
| `src/Ors.Core/Settings/GameSettingsStore.cs:115-137` | `ParseStrict` deserializaba y nada más: `{}` daba un `GameSettings` con todo en fábrica y validaba | `JsonDocument.Parse` + rechazo si el objeto no trae ningún campo de `WrittenFields` (`:126-131`) |
| `src/Ors.Core/Settings/GameSettingsStore.cs:30-34` | — | `WrittenFields`, derivado por reflexión de las propiedades públicas con lectura y escritura de `GameSettings` |
| `src/Ors.Core/Settings/KeyBindingsStore.cs:180-185` | `FromJson` sólo miraba versión y JSON roto: `{"Version":1}` validaba con el mapa en su valor inicial de fábrica | rechazo si el documento no declara `Bindings` con al menos una fila, o si el mapa leído queda vacío |
| `src/Ors.Core/Settings/KeyBindingsStore.cs:201-241` | — | `DeclaresBindings`, que mira el JSON crudo porque una tabla ausente y una tabla de fábrica se deserializan al mismo valor |

`PlayerFile.Read` (`src/Ors.Core/Persistence/PlayerFile.cs:263-313`) no se tocó: sigue siendo
el único que decide abrir `nombre.json.bak`, y ahora el validador le da el rechazo que
necesitaba para intentarlo.

## Los campos obligatorios, y por qué

**`ajustes.json`: al menos uno de los campos que el escritor emite.** No todos, y esa es la
decisión que importa. La deserialización tolerante rellena de fábrica **cada** campo del
archivo, así que «el campo que falta» no distingue un archivo vacío de uno viejo: un
`ajustes.json` de una compilación anterior a `413`/`442`/video no tiene `UiLanguage`,
`ParachuteDifficulty`, `Fullscreen` ni `Resolution`, y su ausencia es legítima. Lo que sí
distingue es el conjunto vacío: **toda compilación que escribió el archivo escribió todos
sus campos**, así que ningún archivo real puede traer cero. Cero campos sólo lo produce un
documento vacío o uno editado a mano.

**`teclas.json`: `Bindings` con al menos una fila.** El campo se elige por la misma razón: es
el único que lleva datos del jugador, y `Bindings` ausente conserva su valor inicial de
fábrica (`KeyBindings.cs:297`), así que el objeto leído no delata la ausencia. La fila que
nombra una acción desconocida cuenta como declarada y la descarta el lector de filas; si
todas las filas son desconocidas, el mapa queda vacío y se rechaza, que es lo que
corresponde a un archivo de una versión futura.

**Cómo se distingue «vacío» de «viejo».** `ajustes.json` no lleva campo `Version` (sólo
`GameSettings.CurrentVersion`, `GameSettings.cs:12`, sin propiedad que lo escriba; es la
deuda `D7` de `analisis/DECISIONES-PENDIENTES.md:254`), así que el corte no puede ser por
versión sin cambiar el formato. El corte es **por contenido**: vacío es «no trae ningún
campo del escritor», viejo es «trae algunos y le faltan los posteriores». En `teclas.json`
la versión ya existe y se sigue aplicando primero (`KeyBindingsStore.cs:173-179`), de modo
que un `Version` futuro conserva su mensaje propio; la ausencia de tabla se mide después,
sobre el contenido. Las dos pruebas de preservación fijan justamente los dos documentos
viejos legítimos.

## Tabla de dientes

| # | unidad | archivo | prueba (`[Fact]` literal) | mutación | rojo observado | restitución | veredicto |
|---|---|---|---|---|---|---|---|
| 1 | 725 | `src/Ors.Core/Settings/GameSettingsStore.cs` | `PlayerFileReadersBackupTests.AjustesConArchivoVivoVacioYRespaldoSano_SeCargaDesdeElRespaldo` | `:126-127` vuelve a la guarda vieja: `if (document.RootElement.ValueKind != JsonValueKind.Object)` (acepta el objeto sin campos) | `Con error Ors.Core.Tests.PlayerFileReadersBackupTests.AjustesConArchivoVivoVacioYRespaldoSano_SeCargaDesdeElRespaldo` / `Assert.Equal Failure: Values are not within 6 decimal places Expected: 0,25 (rounded from 0,25) Actual: 0,80000000000000004` / `Con error: 1, Superado: 0, Total: 1` | se repone el bloque y el SHA-256 de `GameSettingsStore.cs` vuelve a `FE04FF8AAFCAD390A006AADE13CBA27B81007735EDFCD4C2EAFB473E28876BD3`, el de la corrida verde | muerde |
| 2 | 725 | `src/Ors.Core/Settings/KeyBindingsStore.cs` | `PlayerFileReadersBackupTests.TeclasConArchivoVivoVacioYRespaldoSano_SeCargaDesdeElRespaldo` | `:180-185` se elimina el `if (!DeclaresBindings(json) \|\| …)` completo | `Con error Ors.Core.Tests.PlayerFileReadersBackupTests.TeclasConArchivoVivoVacioYRespaldoSano_SeCargaDesdeElRespaldo` / `Assert.Equal Failure: Strings differ Expected: "1" Actual: "Equal"` / `Con error: 1, Superado: 0, Total: 1` | se repone el bloque y el SHA-256 de `KeyBindingsStore.cs` vuelve a `EB0CE9EC339AE208363B92DF63061F8188E53543C36B0C98C0F1777D8BBDC8CA`, el de la corrida verde | muerde |

Dos de dos muerden con la mutación de su propio archivo. `DeclaresBindings` queda sin uso
durante la mutación 2 y el proyecto compila igual (un miembro privado sin llamadas no es
error ni advertencia del compilador).

## Lo que estas pruebas no pueden morder

- **El aviso al jugador.** `fromBackup=True` es lo que el llamador convierte en el texto de
  `PlayerFile.BackupNotice` (`PlayerFile.cs:224-231`); que la escena lo muestre lo mide su
  propia autoprueba, no esta unidad.
- **Un archivo real de otra compilación futura.** La prueba de preservación usa el documento
  viejo que sí conocemos (el de `VideoSettingsTests.cs:88-90`, sin los campos de video,
  paracaídas ni idioma). Un `ajustes.json` con campos que esta compilación no conoce se
  sigue leyendo, porque al menos uno de los conocidos viaja en él; no hay prueba con un
  archivo real de una versión posterior porque no existe en esta máquina.
- **`piezas.json` y los demás lectores.** Fuera de la superficie de esta unidad; sus
  validadores no cambiaron.

## Evidencia literal

RED antes del cambio, con los dos literales del revisor reproducidos (2026-12-02):

`text
dotnet test <repo>-worktrees\ors-validadores-2\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~AjustesConArchivoVivoVacioYRespaldoSano_SeCargaDesdeElRespaldo|FullyQualifiedName~TeclasConArchivoVivoVacioYRespaldoSano_SeCargaDesdeElRespaldo"
  Con error Ors.Core.Tests.PlayerFileReadersBackupTests.TeclasConArchivoVivoVacioYRespaldoSano_SeCargaDesdeElRespaldo [137 ms]
  Mensaje de error:
   Assert.Equal Failure: Strings differ
           ↓ (pos 0)
Expected: "1"
Actual:   "Equal"
           ↑ (pos 0)
  Con error Ors.Core.Tests.PlayerFileReadersBackupTests.AjustesConArchivoVivoVacioYRespaldoSano_SeCargaDesdeElRespaldo [26 ms]
  Mensaje de error:
   Assert.Equal Failure: Values are not within 6 decimal places
Expected: 0,25 (rounded from 0,25)
Actual:   0,80000000000000004 (rounded from 0,80000000000000004)

Con error! - Con error:     2, Superado:     0, Omitido:     0, Total:     2, Duración: 160 ms - Ors.Core.Tests.dll (net8.0)
`

VERDE de las cuatro pruebas de la unidad, en el árbol restituido:

`text
dotnet test <repo>-worktrees\ors-validadores-2\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~AjustesConArchivoVivoVacioYRespaldoSano_SeCargaDesdeElRespaldo|FullyQualifiedName~TeclasConArchivoVivoVacioYRespaldoSano_SeCargaDesdeElRespaldo|FullyQualifiedName~AjustesDeUnaVersionAnterior_NoSeTomanPorVacios|FullyQualifiedName~TeclasDeUnaVersionAnteriorConMenosFilas_NoSeTomanPorVacias"
Correctas! - Con error:     0, Superado:     4, Omitido:     0, Total:     4, Duración: 118 ms - Ors.Core.Tests.dll (net8.0)
`

VERDE de las clases tocadas (124 pruebas: lectores con respaldo, ajustes, teclas, video,
fuzz de los dos, límites, paracaídas y teclas fijas):

`text
dotnet test <repo>-worktrees\ors-validadores-2\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~PlayerFileReadersBackupTests|FullyQualifiedName~GameSettingsTests|FullyQualifiedName~KeyBindingsTests|FullyQualifiedName~VideoSettingsTests|FullyQualifiedName~FuzzGameSettingsTests|FullyQualifiedName~FuzzKeyBindingsTests|FullyQualifiedName~PlayerFileReadersSizeLimitTests|FullyQualifiedName~DifficultyParachuteTests|FullyQualifiedName~FixedKeysTests"
Correctas! - Con error:     0, Superado:   124, Omitido:     0, Total:   124, Duración: 489 ms - Ors.Core.Tests.dll (net8.0)
`

Suite completa: 1276 = los 1272 de la línea base más las cuatro pruebas de esta unidad.

`text
dotnet test <repo>-worktrees\ors-validadores-2\tests\Ors.Core.Tests\Ors.Core.Tests.csproj
Correctas! - Con error:     0, Superado:  1276, Omitido:     0, Total:  1276, Duración: 6 s - Ors.Core.Tests.dll (net8.0)
`

Verificación completa de la puerta:

`text
pwsh -NoProfile -File <repo>-worktrees\ors-validadores-2\tools\verify.ps1
Compilación correcta.
    0 Advertencia(s)
    0 Errores
[verde] build OK (codigo 0)
[verde] suite OK (codigo 0)
[ok] --menu-test codigo=0
[ok] --hub-test codigo=0
[verde] verificacion COMPLETA en verde: build, suite y 28 verificaciones de escena.
veredicto: --menu-test = OK (codigo 0) MENUTEST OK
veredicto: --hub-test = OK (codigo 0) HUBTEST OK
cuenta_escenas: OK: 28
codigo_puerta: 0
escena_perf-test_archivos_jugador: intacto
archivo: 20261202T070858Z-78aa6e10
`

Los literales de las dos escenas que escriben o leen ajustes y teclas, tal como los imprimió
esa corrida:

`text
MENUTEST ajustes volumen=0,57/57% calor=1,50/x1,50 warp=1/2x paracaidas=1,35/135 silencio=True bus=True pantalla_completa=True resolucion=1920x1080 aplicado="Minimized 0x0" ancho=520/1280 alto=671/720 margen=24 guardado=True volumen_ok=True calor_ok=True warp_ok=True paracaidas_ok=True releido=True silencio_ok=True video_ok=True alto_ok=True
MENUTEST teclas shift=True reservada="La tecla Shift esta reservada por el juego." p=True q=True conflicto="La tecla Q ya hace otra cosa." mapa_intacto=True atada=True guardada=True estado=True ok=True
HUBTEST respaldo pasos=2 desde_respaldo=True aviso=True texto="Se cargo desafios.json.bak porque desafios.json no se pudo leer; el archivo danado se aparta como desafios.json.danado al guardar." ok=True
HUBTEST OK
`

## El riesgo declarado, medido sobre una copia de los archivos reales

Un validador más estricto que rechace un archivo real del jugador es peor que el defecto:
`Load` degradaría a fábrica (perdería sus preferencias) y además el primer guardado
apartaría su archivo como `.danado`. Se midió con una **copia** de
`ajustes.json` (265 B) y `ajustes.json.bak` (265 B) del perfil real, en un directorio propio
de `%TEMP%`, borrado al terminar; los originales se abrieron sólo para leer:

`text
copia=ajustes.json:265B
copia=ajustes.json.bak:265B
copia=teclas.json:AUSENTE
copia=teclas.json.bak:AUSENTE
real ajustes: volumen=0,31 mudo=True warp=2 calor=1,2 paracaidas=1,35 dificultad=Realistic pantalla=True resolucion=1920x1080 idioma=Spanish fromBackup=False
bak ajustes: idioma=1
real con volumen 0.42: volumen=0,42 fromBackup=False
viejo dos campos: volumen=0,42 mudo=True idioma=Spanish fromBackup=False
vacio sin respaldo: volumen=0,8 fromBackup=False
real teclas existe=False
teclas escritas: zoom=1 fromBackup=False
`

Qué dice cada línea:

- El archivo real carga **todos** sus valores y `fromBackup=False`: no se pierde nada.
- El `.bak` real difiere del vivo en un solo campo (`UiLanguage`: vivo `0` = Spanish,
  respaldo `1` = English), así que el idioma cargado delata de dónde salió la lectura. Cargó
  `Spanish`: el vivo, no el respaldo.
- Un archivo real **viejo** con dos campos (`MasterVolume` y `Muted`) sigue siendo aceptado:
  el volumen del archivo manda, el idioma estrena fábrica y no se abre el respaldo.
- Un documento vacío **sin** respaldo sigue degradando a fábrica sin lanzar.
- `teclas.json` **no existe** en el perfil real (el jugador nunca remapeó una tecla), así que
  el riesgo de rechazar un `teclas.json` real no se puede medir con un archivo real: la
  única evidencia es que el archivo que escribe el juego (`KeyBindingsStore.Save`) se relee
  entero, que es lo que mide `teclas escritas: zoom=1 fromBackup=False` y lo que ya hacían
  `GuardarYCargar_ArchivoReal` y `UnArchivoIntegramenteValido_SeCargaLasTreintaFilas`.

## Recuento

| veredicto | mutaciones | filas |
|---|---:|---:|
| detectadas (al menos un rojo observado) | 2 | 2 |
| supervivientes | 0 | 0 |
| inválidas (no compilan o rompen el arnés) | 0 | 0 |
| **total** | **2** | **2** |

## Key Learnings

- El corte «al menos un campo» y no «todos» es lo único que separa vacío de viejo sin campo
  de versión: el formato fue agregando campos, y exigir el conjunto completo habría roto
  cada `ajustes.json` anterior a `413`/`442`/video.
- Un validador no distingue un campo ausente de un campo en fábrica mirando el objeto
  deserializado: el valor inicial rellena la ausencia. Por eso los dos validadores miran el
  JSON crudo, y por eso el defecto del `630` sobrevivió al `709`.
- El riesgo se mide con una copia del archivo real y un campo que delate el origen (aquí el
  idioma del `.bak`): si el `.bak` fuera idéntico al vivo, una lectura del respaldo se vería
  exactamente igual que una del archivo bueno.
