# Item 427 — el nucleo devuelve clave o dato, no frase

Estado: **nucleo hecho y suite verde (886)**. El cableado de las **fases** en
`game/Scripts/Hud.Marks.cs` y su prueba de escena en `game/Scripts/SelfTest.Hud.cs`
quedan **pendientes**: los dos archivos los esta editando la unidad 425, asi que
esta unidad los dejo como estaban y entrega la receta exacta.

## Que ya quedo en el nucleo

| Texto | Antes | Ahora | Claves de la tabla |
| --- | --- | --- | --- |
| Motivo de `AbortRules.CanAbort` | `out string` en espanol | `out AbortRejection` (`None`, `EscapeMissing`, `EscapeLost`, `NoControl`, `NoCapsule`) | `hud.telemetry.tower.reason.*` (4) |
| `TransferPlanner.NoPlanReason` y `TransferPlanResult.Rejection` | `string?` en espanol | `TransferBlock?` (`ShipNotInOrbit`, `TargetWithoutOrbit`, `UnknownCentralMass`, `UnmeasurableShipOrbit`, `OpenTargetOrbit`, `SameOrbit`) | `hud.telemetry.noPlan.*` (6) |
| `BurnPhaseText` / `TransferPhaseText` | palabras en castellano dentro del HUD | **pendiente**: las claves `hud.phase.burn.*` (6) y `hud.phase.transfer.*` (8) ya estan en `Localization.cs`, sin lector | `hud.phase.*` (14) |

`AbortResult.Rejection` sigue siendo la frase en espanol del aviso de vuelo
(`Main.ApplyAbortKey`), compuesta por un `RejectionText` privado de `AbortRules`:
misma cadena, byte por byte, que antes. `--mixed-test` la mide entera:
`rechazo="No se puede abortar: El sistema de escape ya no está unido: el aborto
ya se usó o la torre se perdió."`

Ya cableado (no hay que rehacerlo): `Hud.Telemetry.cs:520,537,728-739` elige
`TowerReasonKey` desde `AbortRejection`, y `Hud.Format.cs:111-137` elige
`TransferBlockKey` desde `TransferBlock`. En espanol el texto medido es identico
al de antes (`HUDTEST torre... sin_mando="Torre: 1 torre   armada, sin poder
abortar   La nave no responde a los controles: no se puede abortar."`).

## Receta 1 — fases en `game/Scripts/Hud.Marks.cs`

Reemplaza `BurnPhaseText` (`Hud.Marks.cs:304`) y `TransferPhaseText`
(`Hud.Marks.cs:319`) por un selector de clave mas el texto localizado. El resto
del archivo (marcas, acople, descenso) no cambia.

`csharp
    internal static string BurnPhaseKey(BurnPhase phase) => phase switch
    {
        BurnPhase.Waiting => "hud.phase.burn.waiting",
        BurnPhase.Align => "hud.phase.burn.align",
        BurnPhase.Burn => "hud.phase.burn.burn",
        BurnPhase.Done => "hud.phase.burn.done",
        BurnPhase.Aborted => "hud.phase.burn.aborted",
        _ => "hud.phase.burn.unknown",
    };

    internal static string BurnPhaseText(BurnPhase phase) => Localized(BurnPhaseKey(phase));

    internal static string TransferPhaseKey(TransferPhase phase) => phase switch
    {
        TransferPhase.WaitWindow => "hud.phase.transfer.waitWindow",
        TransferPhase.Departure => "hud.phase.transfer.departure",
        TransferPhase.Coast => "hud.phase.transfer.coast",
        TransferPhase.Targeting => "hud.phase.transfer.targeting",
        TransferPhase.Capture => "hud.phase.transfer.capture",
        TransferPhase.Done => "hud.phase.transfer.done",
        TransferPhase.Aborted => "hud.phase.transfer.aborted",
        _ => "hud.phase.transfer.unknown",
    };

    internal static string TransferPhaseText(TransferPhase phase) => Localized(TransferPhaseKey(phase));
`

`Localized` es `Hud.cs:343` (`private static`), accesible porque `Hud` es
`partial`. Las palabras en espanol de la tabla son las mismas de hoy
(`en espera`, `esperando ventana`,...), asi que `SelfTest.Hud.cs:1622-1638`
(`phaseSpanish`, `phasesComplete`) sigue en verde sin tocarlo. Opcional: mudar
`TowerReasonKey` (`Hud.Telemetry.cs:728`) y `TransferBlockKey` (`Hud.Format.cs:111`)
a este archivo para que las cuatro tablas enum->clave vivan juntas.

## Receta 2 — prueba de escena `ingles_nucleo` en `game/Scripts/SelfTest.Hud.cs`

Se perdio al revertir el archivo: es la prueba del cableado pendiente. Cuatro
piezas:

**a)** Constante, despues de `HudSpanishTelemetryWords` (~linea 192):

`csharp
    private static readonly string[] HudSpanishCoreWords =
    {
        "Torre",
        "armada",
        "sin poder abortar",
        "no responde a los controles",
        "no se puede abortar",
        "Destino",
        "sin plan",
        "hace falta estar en orbita",
        "Piloto",
        "en espera",
        "Transferencia",
        "esperando ventana",
    };
`

**b)** Helper, junto a `TaggedLine` (~linea 2675):

`csharp
    private static string TableLabel(string key)
    {
        string text = Localization.Get(key);
        int hole = text.IndexOf('{');
        return hole < 0 ? text: text[..hole];
    }
`

**c)** Bloque, justo despues de los dos `GD.Print` de `ingles_telemetria`
(~linea 2167), antes de `bool hudAccentFree`. Usa `phaseNode`, `phaseOrbit`,
`phasePlan`, `phaseSim`, `phaseVessel`, `towerVessel`, `towerSim`, `moon`,
`viewport`, todos ya en alcance:

`csharp
        hud.Burn = new BurnAutopilot(
            phaseNode,
            phaseNode.BurnDuration(phaseVessel.EffectiveIsp, phaseVessel.MassFlow, phaseVessel.TotalMass));
        hud.Target = moon;
        hud.Transfer = phasePlan;
        hud.TransferPilot = phasePlan is null
            ? null: new TransferAutopilot(phasePlan, phaseOrbit, phaseVessel, moon);

        towerVessel.HasControl = false;
        var coreSpanishTower = MeasureTelemetry(hud, towerSim, towerVessel, viewport);
        towerVessel.HasControl = true;

        hud.Target = moon;
        hud.Transfer = null;
        var coreSpanishNoPlan = MeasureTelemetry(hud, towerSim, towerVessel, viewport);

        hud.Target = moon;
        hud.Transfer = phasePlan;
        hud.TransferPilot = phasePlan is null
            ? null: new TransferAutopilot(phasePlan, phaseOrbit, phaseVessel, moon);
        var coreSpanishPhase = MeasureTelemetry(hud, phaseSim, phaseVessel, viewport);

        Localization.SetLanguage(Language.English);

        towerVessel.HasControl = false;
        var coreEnglishTower = MeasureTelemetry(hud, towerSim, towerVessel, viewport);
        towerVessel.HasControl = true;

        hud.Target = moon;
        hud.Transfer = null;
        var coreEnglishNoPlan = MeasureTelemetry(hud, towerSim, towerVessel, viewport);

        hud.Target = moon;
        hud.Transfer = phasePlan;
        hud.TransferPilot = phasePlan is null
            ? null: new TransferAutopilot(phasePlan, phaseOrbit, phaseVessel, moon);
        var coreEnglishPhase = MeasureTelemetry(hud, phaseSim, phaseVessel, viewport);

        string coreEnglishTowerLine =
            TaggedLine(coreEnglishTower.Text, TableLabel("hud.telemetry.tower")) ?? string.Empty;
        string coreEnglishNoPlanLine =
            TaggedLine(coreEnglishNoPlan.Text, TableLabel("hud.telemetry.target.noPlanReason")) ?? string.Empty;
        string coreEnglishPilotLine =
            TaggedLine(coreEnglishPhase.Text, TableLabel("hud.telemetry.pilot")) ?? string.Empty;
        string coreEnglishTransferLine =
            TaggedLine(coreEnglishPhase.Text, TableLabel("hud.telemetry.transferPilot")) ?? string.Empty;

        string[] coreEnglishExpected =
        {
            Localization.Get("hud.telemetry.tower.reason.noControl"),
            Localization.Get("hud.telemetry.noPlan.shipNotInOrbit"),
            Localization.Get("hud.phase.burn.waiting"),
            Localization.Get("hud.phase.transfer.waitWindow"),
        };

        Localization.SetLanguage(Language.Spanish);

        string coreSpanishTowerLine =
            TaggedLine(coreSpanishTower.Text, TableLabel("hud.telemetry.tower")) ?? string.Empty;
        string[] coreSpanishTowerCells = coreSpanishTowerLine.Split("   ");
        string coreSpanishNoPlanLine =
            TaggedLine(coreSpanishNoPlan.Text, TableLabel("hud.telemetry.target.noPlanReason")) ?? string.Empty;
        string coreSpanishPilotLine =
            TaggedLine(coreSpanishPhase.Text, TableLabel("hud.telemetry.pilot")) ?? string.Empty;
        string coreSpanishTransferLine =
            TaggedLine(coreSpanishPhase.Text, TableLabel("hud.telemetry.transferPilot")) ?? string.Empty;

        string coreEnglish = string.Join(
            "\n",
            coreEnglishTowerLine,
            coreEnglishNoPlanLine,
            coreEnglishPilotLine,
            coreEnglishTransferLine);

        string[] coreStillSpanish = HudSpanishCoreWords.Where(word => coreEnglish.Contains(word, System.StringComparison.Ordinal)).ToArray;
        string[] coreEnglishMissing = coreEnglishExpected.Where(text => !coreEnglish.Contains(text, System.StringComparison.Ordinal)).ToArray;

        bool coreSpanishSame = coreSpanishTowerCells.Length == 3
                               && coreSpanishTowerCells[1] == "armada, sin poder abortar"
                               && coreSpanishTowerCells[2]
                                   == "La nave no responde a los controles: no se puede abortar."
                               && coreSpanishNoPlanLine
                                   == $"Destino {moon.DisplayName}: sin plan (hace falta estar en orbita)"
                               && coreSpanishPilotLine.StartsWith("Piloto en espera: ", System.StringComparison.Ordinal)
                               && coreSpanishTransferLine
                                   == $"Transferencia {moon.DisplayName}: esperando ventana";
        bool coreEnglishFits = coreEnglishTower.Fits && coreEnglishNoPlan.Fits && coreEnglishPhase.Fits;
        bool coreOk = coreSpanishSame
                      && coreStillSpanish.Length == 0
                      && coreEnglishMissing.Length == 0
                      && coreEnglishFits;

        hud.Burn = null;
        hud.Transfer = null;
        hud.Target = null;
        hud.TransferPilot = null;

        GD.Print($"HUDTEST ingles_nucleo torre_ancho={coreEnglishTower.Width}/{Measure(viewport.X)} " +
                 $"destino_ancho={coreEnglishNoPlan.Width}/{Measure(viewport.X)} " +
                 $"fases_ancho={coreEnglishPhase.Width}/{Measure(viewport.X)} " +
                 $"entra={coreEnglishFits} " +
                 $"restan_espanol={(coreStillSpanish.Length == 0 ? "ninguna": string.Join(" | ", coreStillSpanish))} " +
                 $"faltan_ingles={(coreEnglishMissing.Length == 0 ? "ninguna": string.Join(" | ", coreEnglishMissing))} " +
                 $"espanol_igual={coreSpanishSame} ok={coreOk}");
        GD.Print($"HUDTEST ingles_nucleo lineas torre=\"{Flatten(coreEnglishTowerLine)}\" " +
                 $"destino=\"{coreEnglishNoPlanLine}\" " +
                 $"piloto=\"{coreEnglishPilotLine}\" " +
                 $"transferencia=\"{coreEnglishTransferLine}\"");
`

**d)** Tres remates: `coreEnglishTower.Width, coreEnglishNoPlan.Width,
coreEnglishPhase.Width` en `measuredWidths` (junto a `summaryEnglish.Width`),
`&& coreOk` en `bool ok` (junto a `englishTelemetryOk`), y los seis textos nuevos
(`coreSpanish*`/`coreEnglish*`) en la cadena de `hudAccentFree`.

Antes de la receta 1 el bloque sale rojo (`restan_espanol=Torre|armada|...`,
`faltan_ingles=hud.phase.burn.waiting|...`); despues queda `ok=True`. La
mutacion que muerde: cambiar en `TowerReasonKey` `NoControl` por `escapeMissing`
deja `espanol_igual=False` (la tercera celda publica el motivo del escape) y
`faltan_ingles=The ship does not answer the controls: it cannot abort.`, con
`ok=False`.

## Receta 3 — documentos (los aplica el padre)

`text
archivo: PRUEBAS.md
donde: fila de `--hud-test` en la tabla de banderas
antes:... `ingles`, `ingles_telemetria`, `piloto`,...
despues:... `ingles`, `ingles_telemetria`, `ingles_nucleo`, `piloto`,...
comando: Godot --headless --path game -- --hud-test
`

`text
archivo: PRUEBAS.md
donde: parrafo de conteo de «Que emite --hud-test» (hoy dice 37 lineas y veinte familias)
antes: Las 37 lineas con prefijo
`HUDTEST ` se reparten en veinte familias,...
`acople=6, ancho=3, anclaje=1, bitacora=1, booster=1, carenado=1, dano=1, energia=1, faltan=1, ingles=1, ingles_telemetria=2, paracaidas=1, piezas=1, piloto=1, redaccion=2, renglones=1, ruedas=1, telemetria=9, texto=1, torre=1`.
despues: Las 39 lineas con prefijo
`HUDTEST ` se reparten en veintiuna familias,...
`acople=6, ancho=3, anclaje=1, bitacora=1, booster=1, carenado=1, dano=1, energia=1, faltan=1, ingles=1, ingles_nucleo=2, ingles_telemetria=2, paracaidas=1, piezas=1, piloto=1, redaccion=2, renglones=1, ruedas=1, telemetria=9, texto=1, torre=1`.
comando: Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST'
`

`text
archivo: PRUEBAS.md
donde: tabla «Que emite --hud-test», despues de la fila `ingles_telemetria`
antes: (falta la fila)
despues: | `ingles_nucleo` | 2 | `torre_ancho=<n>/<n> destino_ancho=<n>/<n> fases_ancho=<n>/<n> entra=<bool> restan_espanol=<literales> faltan_ingles=<claves> espanol_igual=<bool> ok=<bool>`, con `ninguna` en los dos campos de lista; y `lineas torre="<texto>" destino="<texto>" piloto="<texto>" transferencia="<texto>"`, las cuatro lineas medidas en ingles | 
comando: Godot --headless --path game -- --hud-test
`

`text
archivo: PRUEBAS.md
donde: viñeta de la torre de escape en «Que vigila --hud-test»
antes:... con el motivo que devuelve `AbortRules.CanAbort` en una tercera celda...
despues:... con el motivo de `AbortRules.CanAbort` en una tercera celda (el nucleo devuelve `AbortRejection` desde el item 427 y la frase sale de `hud.telemetry.tower.reason.*`, asi que `motivo="NoControl"` en la linea del autotest es el codigo, no el texto)...
comando: Godot --headless --path game -- --hud-test
`

`text
archivo: ESTADO.md
donde: viñeta «HUD» del mapa de suites
antes: - **HUD**: franja, telemetria en los dos idiomas, piezas, topes de ancho y bitacora - `--hud-test` (veinte familias).
despues: - **HUD**: franja, telemetria en los dos idiomas, piezas, motivos y fases del nucleo, topes de ancho y bitacora - `--hud-test` (veintiuna familias).
comando: Godot --headless --path game -- --hud-test
`
