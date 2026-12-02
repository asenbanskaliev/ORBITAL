# 497. El 5d con los dos niveles cruzados

## Que cambia

`game/Scripts/SelfTest.Fleet.cs`, bloque 5d: los ajustes del jugador quedan en su
valor de fabrica (dificultad Normal, calor y paracaidas en 1,0) y la partida se
pasa en Dificil. La expectativa sale de una instancia de fabrica
(`Ors.Core.Settings.GameSettings.Default`), no del objeto que se acaba de mover,
y el veredicto exige que las dos naves y la del relevo midan el Dificil.

Antes la expectativa se armaba con los mismos ajustes que viajaban como
argumento (`preset=Hard`, expectativa de `HeatMultiplierFor(Hard)`, llamada con
`Difficulty.Hard`), asi que medir la constante daba lo mismo que medir la puerta.

## Lineas cambiadas

Antes:

`text
            GameFlow.Settings.Difficulty = Difficulty.Hard;
            GameFlow.Settings.ParachuteDifficulty = 0.5;
            hardHeat = GameFlow.Settings.HeatMultiplierFor(Difficulty.Hard);
            hardChute = GameFlow.Settings.ParachuteMultiplierFor(Difficulty.Hard);
`

Despues:

`text
            GameFlow.Settings.Difficulty = factorySettings.Difficulty;
            GameFlow.Settings.HeatDifficulty = factorySettings.HeatDifficulty;
            GameFlow.Settings.ParachuteDifficulty = factorySettings.ParachuteDifficulty;
            hardHeat = factorySettings.HeatMultiplierFor(Difficulty.Hard);
            hardChute = factorySettings.ParachuteMultiplierFor(Difficulty.Hard);
`

La llamada no cambia: `Main.ApplyFlightSettings(GameFlow.Settings, Difficulty.Hard,...)`.

## Mutacion: componer con la preferencia

`game/Scripts/Main.cs` (hash previo del archivo,
`DC8C60B742D69C8BD77A5B24D3733A77DE7D724BCC9CD5D9415BA9D6BDE94A3F`):

`text
-            settings.HeatMultiplierFor(difficulty),
-            settings.ParachuteMultiplierFor(difficulty),
+            settings.HeatMultiplierFor(settings.Difficulty),
+            settings.ParachuteMultiplierFor(settings.Difficulty),
`

Es el defecto del 472. Revertida al terminar: el hash vuelve a ser
`DC8C60B742D69C8BD77A5B24D3733A77DE7D724BCC9CD5D9415BA9D6BDE94A3F`.

## Rojo y verde

Con el 5d viejo la mutacion **sobrevive** (las dos dificultades eran Hard, asi
que componer con la preferencia mide lo mismo):

`text
FLEETTEST 5d dificultad preset=Hard calor=x0,96/x0,96 paracaidas=x0,43/x0,43 relevo=Dificil 2 tras_relevo=x0,96/x0,43 ok=True
FLEETTEST OK
exit=0
`

Con el 5d cruzado la misma mutacion cae:

`text
FLEETTEST 5d ajuste=Normal partida=Hard calor=x1,00/x1,00 esperado=x0,80/x0,85 paracaidas=x1,00/x1,00 relevo=Dificil 2 tras_relevo=x1,00/x1,00 ok=False
FLEETTEST FALLIDO
exit=1
`

Sin la mutacion:

`text
FLEETTEST 5d ajuste=Normal partida=Hard calor=x0,80/x0,80 esperado=x0,80/x0,85 paracaidas=x0,85/x0,85 relevo=Dificil 2 tras_relevo=x0,80/x0,85 ok=True
FLEETTEST OK
exit=0
`

`dotnet test Ors.slnx`: `Con error: 0, Superado: 998, Omitido: 0, Total: 998`.
Sin cambio de cifra: la prueba es de escena.

## Fragmento de documentacion

Aplicar **despues** del fragmento de `458-dificultad-flota.md` sobre las mismas
filas: ese fragmento todavia no esta aplicado en `PRUEBAS.md` y la fila vigente
no nombra el 5d.

`text
archivo: PRUEBAS.md
donde: tabla de banderas (linea 312) y tabla de rendimiento (linea 545), fila de `--fleet-test`
antes: `FLEETTEST 5d dificultad preset/calor/paracaidas/relevo/tras_relevo/ok`
despues: `FLEETTEST 5d ajuste/partida/calor/esperado/paracaidas/relevo/tras_relevo/ok`
comando: Godot --headless --path game -- --fleet-test
`

## Limites

- No se corrio el 5d viejo **sin** la mutacion: con los dos niveles en Hard la
  mutacion y el codigo original calculan lo mismo (`HeatMultiplierFor(Hard)` con
  `settings.Difficulty == Hard`), y el `x0,96/x0,96 x0,43/x0,43` observado
  coincide con la linea vigente ya registrada en
  `analisis/cambios/486-effective-lector.md:68`.
- `Main.cs` no queda modificado: el hash final es el mismo que el inicial.
