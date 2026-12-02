# Unidad 411 — creación de mundo (`WorldSettings`)

Este fragmento declara dos cosas: los documentos que la unidad invalida y, sobre
todo, **qué ajustes de la pantalla de mundo de la referencia NO entraron y por qué**.
Un ajuste que no cambia nada observable no es un ajuste: es una promesa vacía.

## Lo que entró

| Ajuste | Efecto observable | Dónde |
| --- | --- | --- |
| `Difficulty` | elige el preset con el que se construye el sistema: radio, distancia orbital, atmósfera y escalas de pieza | `src/Ors.Core/World/WorldSettings.cs`, `DefaultSolarSystem.Create(WorldSettings)` |
| `TerrainSeed` | cambia el relieve de todos los cuerpos y, con él, la costa (el nivel del mar se mide sobre el terreno generado) | `TerrainGenerator` (semilla xor con el nombre del cuerpo), `SolarSystem.Settings` |

Los dos viajan con la partida (`SaveGame.World`) y se releen con
`SaveGameService.ReadWorld(json)` **antes** de construir el sistema, que es lo
que hace que el vuelo cargado caiga sobre el mismo suelo.

## Diferencias declaradas: candidatos que hoy no tienen efecto

- **Resolución de dibujo / muestreo del terreno**: el núcleo no la parametriza.
  Los pasos de muestreo son constantes de `SolarSystem` (`TerrainChunkSpan`,
  `TerrainChunkStep`). Ofrecerla como ajuste de mundo sería mentir: no cambiaría
  nada.
- **Escala libre del sistema**: existe **sólo** como preset de dificultad
  (`DifficultyPreset.SystemScale`). No hay una escala independiente que el
  jugador pueda mover, y agregarla dejaría dos fuentes para el mismo número.
- **Cantidad de cuerpos**: `DefaultSolarSystem.Create` es una lista fija de 40
  cuerpos. Nada la parametriza; un ajuste "cuántos planetas" no tendría dónde
  aplicarse.
- **Pantalla de creación en sí**: `Menu.cs`, `Main.cs` y `SettingsPanel.cs`
  pertenecen a otra unidad, así que el ajuste se puede elegir y guardar por el
  núcleo (y se demuestra con `--world-test`), pero el menú todavía no lo pide.
  Cuando esa unidad cablee `WorldSettings`, `Main.LoadSolarSystem` debe leerlo de
  la partida con `SaveGameService.ReadWorld` antes de `SaveGameService.Load`.

## Fragmentos

`text
archivo: PRUEBAS.md
donde: bloque de comandos de autotest, después del bloque de `--perf-test` (líneas 277-278)
antes: (falta el bloque de `--world-test`)
despues:
# Mundo: semilla del terreno, dificultad y su viaje con la partida
Godot... --headless --path game -- --world-test
comando: Godot_v4.7.2-stable_mono_win64_console.exe --headless --path game -- --world-test
`

`text
archivo: PRUEBAS.md
donde: tabla «Autotest | Líneas», fila nueva después de la de `--mar-test` (línea 310)
antes: (falta la fila)
despues: | `--world-test` | `WORLDTEST 1 semillas=<a>,<b> muestras=<n> distintas=<n> relieve=<m>/<m> ok=<bool>`, `WORLDTEST 2 misma_semilla/<bool> sin_semilla/<bool> dificultad_sin_semilla=<nivel> ok=<bool>`, `WORLDTEST 3 normal=<nivel>/<m> realista=<nivel>/<m> escala=<n> ok=<bool>`, `WORLDTEST 4 dificultad=<nivel> semilla=<n> releida=<nivel>/<n> terreno_igual=<bool> vuelo=<bool> archivo_borrado=<bool> ok=<bool>`, y el cierre `WORLDTEST OK`/`WORLDTEST FALLIDO` |
comando: Godot_v4.7.2-stable_mono_win64_console.exe --headless --path game -- --world-test
`

`text
archivo: PRUEBAS.md
donde: párrafo «El reparto de las banderas no se escribe a mano» (líneas 321-324)
antes: que hoy devuelve veintiséis coincidencias para veinticinco banderas únicas
       (`--editor-test` aparece dos veces, una por cada `Array.IndexOf` de `Editor.cs`);
       `SelfTest.TryRun` despacha veintidós de ellas, `Menu.cs` y `Editor.cs` agregan
       una cada uno y `--perfil` es la modificadora que lee la escena de perfil.
despues: que hoy devuelve veintiocho coincidencias para veintisiete banderas únicas
         (`--editor-test` aparece dos veces, una por cada `Array.IndexOf` de `Editor.cs`);
         `SelfTest.TryRun` despacha veinticuatro de ellas, `Menu.cs` y `Editor.cs` agregan
         una cada uno y `--perfil` es la modificadora que lee la escena de perfil.
comando: Select-String -Path game/Scripts/*.cs -Pattern '"--[a-z0-9-]+"' -AllMatches
nota: la línea ya venía atrasada en una bandera: antes de esta unidad el comando daba
      veintisiete coincidencias, veintiséis únicas y veintitrés despachadas por
      `SelfTest.TryRun` (`--mar-test`).
`

`text
archivo: PRUEBAS.md
donde: tabla «Datos de control», fila `Banderas de autotest` (línea 539)
antes: | Banderas de autotest | 24 | `pwsh tools/verify.ps1 -ListarEscenas` imprime las escenas que corre la verificación, una por línea; `Select-String -Path game/Scripts/*.cs -Pattern '"--[a-z0-9-]+"' -AllMatches` devuelve veintitrés coincidencias en el código y veintidós banderas únicas (`--editor-test` dos veces) |
despues: | Banderas de autotest | 26 | `pwsh tools/verify.ps1 -ListarEscenas` imprime las escenas que corre la verificación, una por línea; `Select-String -Path game/Scripts/*.cs -Pattern '"--[a-z0-9-]+"' -AllMatches` devuelve veintiocho coincidencias en el código y veintisiete banderas únicas (`--editor-test` dos veces) |
comando: pwsh tools/verify.ps1 -ListarEscenas  (hoy imprime 25 líneas; pasa a 26 cuando
         `--world-test` entre en `$autotests`, ver el último fragmento)
`

`text
archivo: PRUEBAS.md
donde: cifras de casos y suites (líneas 23, 29, 76 y 538)
antes: 848 casos en 109 suites / «el runner informa 848» / «cerrar en 848» / «| Casos y suites | 848 casos en 109 suites |»
despues: 855 casos en 110 suites / «el runner informa 855» / «cerrar en 855» / «| Casos y suites | 855 casos en 110 suites |»
comando: dotnet test --list-tests  (hoy enumera 855 casos; la suite pasa de 109 a 110
         porque esta unidad agrega una clase de prueba, `WorldSettingsTests`, con siete casos)
`

`text
archivo:NAL.md, analisis/AUDITORIAS-POR-MUTACION.md, analisis/DISENO-BASES.md
donde: toda aparición de la cifra vieja del runner
antes: 848 casos / 109 suites
despues: 855 casos / 110 suites
comando: dotnet test --list-tests  (y `Select-String -Path *.md,analisis/*.md -Pattern "848"` para encontrarlas; la lista de líneas la da el propio comando)
`

`text
archivo: tools/verify.ps1
donde: lista `$autotests` (líneas 155-175)
antes: '--mar-test',
       '--career-test'
despues: '--mar-test',
         '--world-test',
         '--career-test'
comando: pwsh tools/verify.ps1 -ListarEscenas
motivo: `--world-test` no se corre en la verificación hasta que esté en la lista.
        No lo editó esta unidad porque `tools/` está fuera de su superficie.
`
