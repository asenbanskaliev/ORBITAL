# Dientes de la escena en los tres lectores del 716

Ítem 716, riesgo declarado por el `709` (`PRUEBAS-DIENTES-LECTORES.md:106-120`):
los lectores nuevos del núcleo abrían el `.bak`, pero la escena seguía leyendo
`carrera.json`, `mejoras.json` y `desafios.json` con `File.ReadAllText` +
`FromJson`. En el juego, un archivo vivo roto caía al valor de fábrica y el
respaldo sano no se miraba nunca. El `709` lo dejó escrito y probado en el
núcleo, no en la escena.

Esta unidad cambia los llamadores y mide la escena. Los dientes son de escena:
la regla vive en `game/Scripts/Main.cs` y `game/Scripts/Hub.cs`, fuera de
`--list-tests`, así que sus filas van con `bandera` y el índice las lee como
tablas de escena, igual que `PRUEBAS-DIENTES-CARRERA-ESCENA.md` y las otras
seis. No hay `[Fact]` nuevo en `tests/Ors.Core.Tests/` porque no hay nada que
probar allí que el `709` no haya probado ya: el hueco estaba en el llamador.
Por eso este informe no mueve el recuento del runner ni deja una suite sin
auditoría.

## Qué cambió, con su línea

| archivo | antes | después |
|---|---|---|
| `game/Scripts/Main.cs:814` | `CareerState.FromJson(System.IO.File.ReadAllText(careerPath))` | `CareerState.LoadFile(careerPath, out bool fromBackup)` + `BackupNoticeFor(fromBackup, careerPath)` |
| `game/Scripts/Main.cs:831` | `CareerUpgrades.FromJson(System.IO.File.ReadAllText(upgradePath), career)` | `CareerUpgrades.LoadFile(upgradePath, career, out bool fromBackup)` + su aviso |
| `game/Scripts/Hub.cs:121` | `ChallengeProgress.FromJson(System.IO.File.ReadAllText(GameFlow.ChallengePath))` | `ChallengeProgress.LoadFile(GameFlow.ChallengePath, out bool fromBackup)` + `Main.BackupNoticeFor` |
| `game/Scripts/Main.cs:4459` | `ChallengeProgress.FromJson(System.IO.File.ReadAllText(GameFlow.ChallengePath))` | idem, en la puerta estática `Main.LoadChallengeProgress(string, out string?)` |

La cuarta fila es el mismo frente: el arranque del vuelo leía `desafios.json`
por su cuenta además del hub, así que dejarla sin tocar habría dejado el archivo
sin abrir el `.bak` en la escena que el ítem nombra. Para poder medirla se
extrajo el cuerpo a una puerta estática interna, sin cambiar el comportamiento
de la lectura normal; el aviso de las tres se compone con el mecanismo que ya
existía para la partida (`Main.BackupNoticeFor`, `Main.cs:569`) y entra en
`Main.StartNotices` y en `Hub.Notice`, sin texto nuevo inventado.

## Tabla de dientes

| bandera | caso | mutación | rojo observado | restitución | veredicto |
|---|---|---|---|---|---|
| `--career-test` | `CAREERTEST respaldo` mitad carrera | `Main.cs:814` vuelve a `CareerState.FromJson(System.IO.File.ReadAllText(careerPath))` con `bool fromBackup = false` | `carrera_fondo=1200 carrera_respaldo=False carrera_aviso=False carrera_texto="No se pudo leer la carrera (El estado de carrera no es JSON válido.). Se empieza de nuevo."` y `CAREERTEST FALLIDO`, código de salida 1 | `dotnet build <repo>-worktrees\ors-llamadores-3\Ors.slnx -t:Rebuild`; SHA-256 de `Main.cs` `AD87086393B3AEF14222C0F0D1FB102E935DD92CA711B59A2588638BD0CE9694`, el mismo de la corrida verde | muerde |
| `--career-test` | `CAREERTEST respaldo` mitad mejoras | `Main.cs:831` vuelve a `CareerUpgrades.FromJson(System.IO.File.ReadAllText(upgradePath), career)` con `bool fromBackup = false` | `mejoras_respaldo=False mejoras_aviso=False mejoras_texto="No se pudo leer el progreso de mejoras (El progreso de mejoras no es JSON válido.). Se vuela sin mejoras."` y `CAREERTEST FALLIDO`, código 1 | `-t:Rebuild`; SHA-256 de `Main.cs` idéntico al de la corrida verde | muerde |
| `--hub-test` | `HUBTEST respaldo` (desafíos, puerta del hub) | `Hub.cs:121` vuelve a `ChallengeProgress.FromJson(System.IO.File.ReadAllText(GameFlow.ChallengePath))` con `bool fromBackup = false` | `HUBTEST respaldo pasos=0 desde_respaldo=False aviso=False texto="No se pudo leer el progreso de desafios: El progreso de desafíos no es JSON válido." ok=False` y `HUBTEST FALLIDO`, código 1 | `-t:Rebuild`; SHA-256 de `Hub.cs` `290070FF9171B723830211F8DB52F93A8D80E5C15C3A3FB5B2BB7E73F98BE7ED`, el mismo de la corrida verde | muerde |

Tres de tres muerden con la mutación de su propia línea. La mitad de desafíos
del arranque del vuelo (`Main.LoadChallengeProgress`) no tiene fila propia: la
mide la misma bandera del `--career-test` que la mitad de desafíos, y su rojo se
observó en la corrida RED con las cuatro líneas viejas.

## Lo que la prueba no puede morder

- **El aviso en el HUD.** La escena arma el texto con `Main.StartNotices`, que ya
  tenía su prueba en `--save-test` (`SAVETEST 10d`); acá se afirma el aviso que
  llega a esa unión, no la etiqueta dibujada. `--hud-test` mide la escritura.
- **El control sano de los tres archivos** se mide dentro de la misma mitad
  (`sano=True`) pero no lleva fila: es la otra mitad de la regla, un vivo válido
  no abre el `.bak`, y se ejerce en todas las corridas verdes sin mutación
  propia. Los controles negativos del núcleo están en
  `PlayerFileReadersBackupTests` (`analisis/PRUEBAS-DIENTES-LECTORES.md:30-45`).
- **El editor.** `Editor.cs:2061`, `:2148` y `:2178` siguen leyendo los mismos
  tres archivos con `File.ReadAllText`. No están en la superficie del 716 y no
  se tocaron; quedan para su propia unidad.

## Evidencia literal

RED de la escena, antes del cambio (código de salida 1). Las tres mitades falsas
y el control sano verdadero: el juego caía a fábrica sin mirar el `.bak`.

`text
%LOCALAPPDATA%\Programs\Godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe --headless --path <repo>-worktrees\ors-llamadores-3\game --quit-after 200000 -- --career-test
CAREERTEST respaldo carrera_fondo=1200 carrera_respaldo=False carrera_aviso=False carrera_texto="No se pudo leer la carrera (El estado de carrera no es JSON válido.). Se empieza de nuevo." mejoras_respaldo=False mejoras_aviso=False mejoras_texto="No se pudo leer el progreso de mejoras (El progreso de mejoras no es JSON válido.). Se vuela sin mejoras." desafios_respaldo=False desafios_aviso=False desafios_texto="No se pudo leer el progreso de desafios (El progreso de desafíos no es JSON válido.). Se empieza sin progreso." sano=True
CAREERTEST FALLIDO
EXIT=1
`

`text... 'res://Scenes/Hub.tscn' -- --hub-test
HUBTEST respaldo pasos=0 desde_respaldo=False aviso=False texto="No se pudo leer el progreso de desafios: El progreso de desafíos no es JSON válido." ok=False
HUBTEST FALLIDO
EXIT=1
`

GREEN después de cambiar las cuatro líneas:

`text
CAREERTEST respaldo carrera_fondo=900 carrera_respaldo=True carrera_aviso=True carrera_texto="Se cargo carrera.json.bak porque carrera.json no se pudo leer; el archivo danado se aparta como carrera.json.danado al guardar." mejoras_respaldo=True mejoras_aviso=True mejoras_texto="Se cargo mejoras.json.bak porque mejoras.json no se pudo leer; el archivo danado se aparta como mejoras.json.danado al guardar." desafios_respaldo=True desafios_aviso=True desafios_texto="Se cargo desafios.json.bak porque desafios.json no se pudo leer; el archivo danado se aparta como desafios.json.danado al guardar." sano=True
CAREERTEST OK
EXIT=0
`

`text
HUBTEST respaldo pasos=2 desde_respaldo=True aviso=True texto="Se cargo desafios.json.bak porque desafios.json no se pudo leer; el archivo danado se aparta como desafios.json.danado al guardar." ok=True
HUBTEST OK
EXIT=0
`

`text
MIXEDTEST OK
EXIT=0
`

Suite del núcleo, sin cambios en `src/`:

`text
dotnet test <repo>-worktrees\ors-llamadores-3\tests\Ors.Core.Tests\Ors.Core.Tests.csproj
Correctas! - Con error:     0, Superado:  1270, Omitido:     0, Total:  1270, Duración: 10 s - Ors.Core.Tests.dll (net8.0)
`

Verificación completa de la puerta, con la tabla ya escrita, el árbol restituido y
recompilado:

`text
pwsh -NoProfile -File <repo>-worktrees\ors-llamadores-3\tools\verify.ps1
[verde] build OK (codigo 0)
[verde] suite OK (codigo 0)
[ok] --mixed-test codigo=0
[ok] --career-test codigo=0
[ok] --hub-test codigo=0
[verde] verificacion COMPLETA en verde: build, suite y 28 verificaciones de escena.
veredicto: --mixed-test = OK (codigo 0) MIXEDTEST OK
veredicto: --career-test = OK (codigo 0) CAREERTEST OK
veredicto: --hub-test = OK (codigo 0) HUBTEST OK
cuenta_escenas: OK: 28
codigo_puerta: 0
id de la corrida: 20261202T064455Z-1e3c9e62
ventana_archivos_jugador: intacto
`

Cero procesos Godot antes y después. La corrida duró `45,9 s` y los archivos del
jugador quedaron `intacto` en la escena con ventana.

Restitución de las tres mutaciones:

`text
Main.cs, SHA-256 antes de la primera mutación: AD87086393B3AEF14222C0F0D1FB102E935DD92CA711B59A2588638BD0CE9694
Main.cs, SHA-256 al cerrar el barrido:         AD87086393B3AEF14222C0F0D1FB102E935DD92CA711B59A2588638BD0CE9694
Hub.cs,  SHA-256 antes de la mutación:         290070FF9171B723830211F8DB52F93A8D80E5C15C3A3FB5B2BB7E73F98BE7ED
Hub.cs,  SHA-256 al cerrar el barrido:         290070FF9171B723830211F8DB52F93A8D80E5C15C3A3FB5B2BB7E73F98BE7ED
dotnet build Ors.slnx -t:Rebuild (cierre):     0 Errores
`

## Recuento

| veredicto | mutaciones | filas |
|---|---:|---:|
| detectadas (al menos un rojo observado) | 3 | 3 |
| supervivientes | 0 | 0 |
| inválidas (no compilan o rompen el arnés) | 0 | 0 |
| **total** | **3** | **3** |

## Key Learnings

- El lector nuevo del núcleo no arregla la escena por sí solo: cinco de los ocho
  archivos ya entraban por él, y los tres que no, seguían cayendo a fábrica con
  el `.bak` sano al lado. El hueco no estaba en la puerta, estaba en el llamador.
- `desafios.json` tenía dos llamadores de escena, no uno: el hub y el arranque
  del vuelo. El ítem nombraba solo el primero; el segundo se cerró en el mismo
  frente para que la escena que el ítem describe quede cubierta de verdad.
- El aviso no se inventó: las tres mitades reusan `Main.BackupNoticeFor`, así que
  el jugador lee el mismo texto que ya conocía de la partida y no hay una
  segunda redacción que mantener.
