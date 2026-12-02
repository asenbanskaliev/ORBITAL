# 630 · el respaldo llega a la pantalla

Ítem 630: `Main.cs` y `GameFlow.cs` no cableaban la recuperación del respaldo
del 626. La carga ya devolvía las naves del `.bak`, pero el jugador no veía el
aviso y el mundo y los tutoriales del archivo recuperado caían a fábrica.

## Fragmentos 1-4 del 626 aplicados, con dos desvíos medidos

1. `LoadStartVessels` con `out bool fromBackup`: aplicado como está.
2. El aviso: la forma `if (fromBackup) { backupNotice = PlayerFile.BackupNotice(...); }`
   quedó como una línea, `backupNotice = BackupNoticeFor(fromBackup, GameFlow.SavePath);`,
   por la misma razón que `WorldForStart` es una función: la prueba de escena
   mide el tramo de la escena y no una copia de la cuenta. `StartNotices` es la
   extracción de la lista de avisos de `_Ready`, con el del respaldo detrás del
   fallo de carga.
3. **El fragmento 3 del 626, tal como está escrito, no recupera el mundo.** Con
   `SaveGameService.ReadWorld(PlayerFile.Read(savePath, WorldTextForStart, out _))`
   el validador de la puerta es `WorldTextForStart`, que devuelve el texto
   original cuando no es un sobre de flota: el vivo corrupto no lanza, la puerta
   no mira el `.bak` y `ReadWorld` revienta fuera de ella. Medido antes del
   cableado: `SAVETEST 10d... mundo=Normal/0... ok=False`. Se aplicó así:

   `text
   archivo: game/Scripts/Main.cs
   donde: WorldForStart, cuerpo (línea 452)
   antes: string text = System.IO.File.ReadAllText(savePath);... return SaveGameService.ReadWorld(text);
   despues: return PlayerFile.Read(savePath, ReadWorldForStart, out _);
            ReadWorldForStart(string text) => SaveGameService.ReadWorld(WorldTextForStart(text));
   `
4. `TutorialsForStart` por `PlayerFile.Read(savePath, SaveGameService.ReadTutorials, out _)`:
   aplicado como está. `ReadTutorials` sí lanza con un texto que no es JSON, así
   que el validador sirve.

## `PRUEBAS.md` — fila de `--save-test` (encadenado al fragmento 7 del 626)

`text
archivo: PRUEBAS.md
donde: fila de `--save-test` en la tabla de banderas (línea 380)
antes:... `SAVETEST 9 sandbox guardado/cargado/otras_apagadas/v4/piezas/borrado/ok`, `SAVETEST 10c respaldo individual/flota/borrado/aviso/ok`, y el cierre `SAVETEST OK`/`SAVETEST FALLIDO`
despues:... `SAVETEST 9 sandbox guardado/cargado/otras_apagadas/v4/piezas/borrado/ok`, `SAVETEST 10c respaldo individual/flota/borrado/aviso/ok`, `SAVETEST 10d arranque_respaldo naves/desde_respaldo/nombre/mundo/cuerpos/tierra/tierra_fabrica/tutorial_vuelo/tutorial_construir/aviso/hud/ok`, `SAVETEST 10e control_sano desde_respaldo/mundo/tutorial_vuelo/tutorial_construir/hud/dos_argumentos/avisos_antiguos/ok`, y el cierre `SAVETEST OK`/`SAVETEST FALLIDO`
comando: Godot --headless --path game -- --save-test
`

El `antes` de este fragmento es el `despues` del fragmento 7 del 626: los dos van
en la misma pasada y en ese orden. Sin el 626, el `antes` real de la línea 380 es
el texto que ya no lleva `SAVETEST 10c`.

## Cifras de la suite

Sin cambios: 1182 casos en 156 suites. Esta unidad no agrega casos de xUnit; la
medición nueva vive en `--save-test`.

## Lo que queda fuera

- El HUD no se instancia en `--save-test`: Godot rechaza `add_child` dentro de
  `Main._Ready` ("Parent node is busy setting up children") y la bandera corre
  ahí. Se mide el literal que la escena entrega a `Hud.ShowMessage` y la
  escritura de la etiqueta la sigue midiendo `--hud-test`.
