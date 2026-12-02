# 626 · el respaldo tiene lector

Esta unidad no toca `game/`. La lectura del respaldo vive en el núcleo
(`PlayerFile.Read`) y los dos lectores de la partida ya la usan
(`SaveGameService.LoadFile`, `FleetSaveService.LoadFile`), con sobrecarga
`out bool fromBackup` y el aviso en `PlayerFile.BackupNotice`.
Los tres puntos de `game/` que siguen leyendo `partida.json` por su cuenta
quedan como fragmentos para la pasada única del cierre: sin ellos la carga ya
recupera el respaldo, pero el jugador no ve el aviso y el mundo y los tutoriales
seguirían cayendo a fábrica sobre un archivo que sí se recuperó.

## 1. `game/Scripts/Main.cs:476` — el lector del arranque informa el respaldo

`text
archivo: game/Scripts/Main.cs
donde: LoadStartVessels, líneas 476-477
antes:
    internal static List<FlightSimulator> LoadStartVessels(string savePath, SolarSystem system)
        => FleetSaveService.LoadFile(savePath, system);
despues:
    internal static List<FlightSimulator> LoadStartVessels(string savePath, SolarSystem system)
        => LoadStartVessels(savePath, system, out _);

    internal static List<FlightSimulator> LoadStartVessels(
        string savePath, SolarSystem system, out bool fromBackup)
        => FleetSaveService.LoadFile(savePath, system, out fromBackup);
motivo: la sobrecarga no rompe a SelfTest.Screens ni a SelfTest.Fleet, que siguen
        llamando la de dos argumentos.
`

## 2. `game/Scripts/Main.cs:234` — el aviso al jugador en el arranque

`text
archivo: game/Scripts/Main.cs
donde: _Ready, declaración de loadError (línea 235)
antes:
        List<FlightSimulator> loadedVessels = new;
        string? loadError = null;
despues:
        List<FlightSimulator> loadedVessels = new;
        string? loadError = null;
        string? backupNotice = null;
`

`text
archivo: game/Scripts/Main.cs
donde: _Ready, línea 241
antes:
                loadedVessels = LoadStartVessels(GameFlow.SavePath, _system);
despues:
                loadedVessels = LoadStartVessels(GameFlow.SavePath, _system, out bool fromBackup);

                if (fromBackup)
                {
                    backupNotice = PlayerFile.BackupNotice(GameFlow.SavePath);
                }
`

`text
archivo: game/Scripts/Main.cs
donde: _Ready, avisos, después del bloque de loadError (línea 335)
antes:
        if (loadError is not null)
        {
            notices.Add($"No se pudo cargar la partida: {loadError}");
        }
despues:
        if (loadError is not null)
        {
            notices.Add($"No se pudo cargar la partida: {loadError}");
        }

        if (backupNotice is not null)
        {
            notices.Add(backupNotice);
        }
`

## 3. `game/Scripts/Main.cs:414` — el mundo sale del mismo archivo que la carga

Sin esto, un `partida.json` vivo corrupto y un `.bak` sano entregan las naves
recuperadas en el mundo de fábrica: el mundo se lee antes y por otra puerta.

`text
archivo: game/Scripts/Main.cs
donde: WorldForStart, líneas 421-443
antes:
        try
        {
            string text = System.IO.File.ReadAllText(savePath);

            if (IsFleetSave(text))
            {
                try
                {
                    text = FleetSaveService.ToJson(FleetSaveService.FromJson(text));
                }
                catch (FleetSaveException)
                {
                    // Sobre ilegible: queda el lector de siempre sobre el texto
                    // original, que es lo que hacía la escena antes del 449.
                }
            }

            return SaveGameService.ReadWorld(text);
        }
        catch (System.Exception exception) when (exception is SaveGameException or System.IO.IOException)
        {
            return factory;
        }
despues:
        try
        {
            return SaveGameService.ReadWorld(
                PlayerFile.Read(savePath, WorldTextForStart, out _));
        }
        catch (System.Exception exception) when (exception is SaveGameException or System.IO.IOException)
        {
            return factory;
        }
`

`text
archivo: game/Scripts/Main.cs
donde: después de WorldForStart (antes de IsFleetSave, línea 446)
antes: (no existe)
despues:
    /// <summary>
    /// Texto de la partida con el que se lee el mundo. Es el validador que
    /// <see cref="PlayerFile.Read"/> usa para decidir si el archivo vivo sirve:
    /// si el sobre no se entiende queda el texto original, como antes del 449.
    /// </summary>
    private static string WorldTextForStart(string text)
    {
        if (!IsFleetSave(text))
        {
            return text;
        }

        try
        {
            return FleetSaveService.ToJson(FleetSaveService.FromJson(text));
        }
        catch (FleetSaveException)
        {
            return text;
        }
    }
`

## 4. `game/Scripts/GameFlow.cs:336` — los tutoriales, por la misma puerta

`text
archivo: game/Scripts/GameFlow.cs
donde: TutorialsForStart, líneas 343-351
antes:
        try
        {
            return SaveGameService.ReadTutorials(System.IO.File.ReadAllText(savePath));
        }
        catch (System.Exception error) when (
            error is SaveGameException or System.IO.IOException or System.UnauthorizedAccessException)
        {
            return new TutorialProgress;
        }
despues:
        try
        {
            return PlayerFile.Read(savePath, SaveGameService.ReadTutorials, out _);
        }
        catch (System.Exception error) when (
            error is SaveGameException or System.IO.IOException or System.UnauthorizedAccessException)
        {
            return new TutorialProgress;
        }
`

## 5. `PRUEBAS.md` — cifras de la suite

`text
archivo: PRUEBAS.md
donde: bloque de la corrida (líneas 23, 30, 34, 41, 88, 629, 691, 692)
antes: 1174 casos en 155 suites / Superado: 1174, Omitido: 0, Total: 1174 / 1174/1174 / informa 1174 / cerrar en 1174
despues: 1182 casos en 156 suites / Superado: 1182, Omitido: 0, Total: 1182 / 1182/1182 / informa 1182 / cerrar en 1182
comando: dotnet test (el runner informa el total; --list-tests para las suites)
`

## 6. `PRUEBAS.md:186` — fila de la suite nueva

`text
archivo: PRUEBAS.md
donde: tabla de suites, después de la fila de `PlayerFileTests`
antes: (falta la fila)
despues:
| `PlayerFileBackupTests` | 8 | Lectura del respaldo `.bak` (ítem 626): un archivo vivo corrupto se carga desde el respaldo con el mismo validador, la carga informa que lo usó y el aviso nombra el archivo y el respaldo; si el vivo valida el respaldo no se abre ni se toca, el archivo que falla queda byte a byte en su sitio, un respaldo con versión no soportada o corrupto no se acepta y sale el error del archivo vivo, sin respaldo se comporta como hoy y un archivo vivo ausente no resucita la versión anterior. |
`

## 7. `PRUEBAS.md:380` — línea nueva de `--save-test`

`text
archivo: PRUEBAS.md
donde: fila de `--save-test` en la tabla de banderas
antes:... `SAVETEST 9 sandbox guardado/cargado/otras_apagadas/v4/piezas/borrado/ok`, y el cierre `SAVETEST OK`/`SAVETEST FALLIDO`
despues:... `SAVETEST 9 sandbox guardado/cargado/otras_apagadas/v4/piezas/borrado/ok`, `SAVETEST 10c respaldo individual/flota/borrado/aviso/ok`, y el cierre `SAVETEST OK`/`SAVETEST FALLIDO`
`

## Lo que queda fuera de este ítem

1. **`sistema.json`** sigue sin recuperación: su lector cae al sistema de
   fábrica con aviso (comportamiento de hoy). La puerta ya sirve para
   agregarla con una línea en `SolarSystemLoader.LoadFile`.
2. **`diseno.json`, `ajustes.json`, `teclas.json` y `piezas.json`** conservan
   su lectura actual. Todos escriben por la puerta y dejan `.bak`.
3. **El `.bak` se sobrescribe en el guardado siguiente**: si el jugador recupera
   el respaldo y guarda sin más, el archivo roto pasa a `.bak` y la copia buena
   se pierde. La recuperación de esta unidad es de solo lectura a propósito (el
   archivo que falla se conserva); cerrar ese hueco pide una política de
   cuarentena y es PRE19-P §2.4 punto 3.
