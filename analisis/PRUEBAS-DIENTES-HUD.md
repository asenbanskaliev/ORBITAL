# Pruebas con dientes: las cinco líneas nuevas del HUD

Auditoría por mutación de las cinco líneas que se agregaron al HUD y que hasta
hoy solo tenían el «rojo forzado» local que la propia prueba se arma: se fuerza
un estado y se comprueba que el texto cambia, pero nadie había neutralizado la
regla de producción para ver si la prueba lo detecta.

Una prueba **muerde** si falla al neutralizar la regla que dice verificar. Si
sigue verde con la regla desactivada, existe, compila y no mide nada.

Las cinco líneas auditadas son las de `game/Scripts/Hud.cs` que leen una regla
del núcleo: energía, sonda/RCS/anillo, paracaídas, torre de escape y señal de
acople. La prueba que las mide es `SelfTest.RunHudTest` (`--hud-test`), sin la
suite del núcleo.

## Método

Por cada línea:

1. Se leyó la regla en producción (`Hud.cs` y `DockingRules.cs`) y la aserción
   de `RunHudTest` (`game/Scripts/SelfTest.cs`) que la cubre.
2. Se aplicó **la mutación mínima en el código de producción**, nunca en la
   prueba.
3. Se recompiló (`dotnet build Ors.slnx`) y se corrió **sólo** el autotest del
   HUD:

   `
   Godot_v4.7.2-stable_mono_win64_console.exe --headless --path game -- --hud-test
   `

   Se registró la línea `HUDTEST` que delata la mutación, el cierre
   `HUDTEST FALLIDO` y el código de salida 1.
4. Se restauró el código, se volvió a compilar y se confirmó `HUDTEST OK` con
   salida 0, más el SHA-256 del archivo mutado igual al de partida.

La compilación no dio advertencias ni errores en ninguna de las diez corridas
(cinco mutadas, cinco restauradas).

## Resumen

**Las cinco muerden.** No hubo ninguna que siguiera verde con su regla
desactivada, así que no hay aserciones faltantes que proponer.

| # | Línea | Mutación (archivo:línea) | Corrida | Veredicto |
|---|-------|--------------------------|---------|-----------|
| 1 | Energía fuera de las ruedas | `game/Scripts/Hud.Telemetry.cs:275`: `if (Vessel.PowerCapacity > 0.0)` → `if (Vessel.PowerCapacity > 0.0 && attached.Count(p => TractionRules.IsWheel(p.Definition)) > 0)` (la celda vuelve a vivir dentro de las ruedas) | `HUDTEST energia sin_ruedas=True cifra="" esperada="Energia: 73/120 unidades" entra=True ok=False` → `HUDTEST FALLIDO`, salida 1 | **Muerde** |
| 2 | Sonda / RCS / Anillo | `game/Scripts/Hud.Telemetry.cs:536`: `if (hasProbe)` → `if (hasProbe \|\| true)` (la línea de `Sonda` se emite siempre) | `HUDTEST piezas sonda=True rcs=True anillo=True ok=False` → `HUDTEST FALLIDO`, salida 1 | **Muerde** |
| 3 | Paracaídas | `game/Scripts/Hud.Telemetry.cs:388`: `parachutesOpen++;` → `parachutesOpen += 0;` (la lectura ignora el estado de la pieza: siempre plegado) | `HUDTEST paracaidas... linea="Paracaidas: 1 plegado   area 6,00 m2   abre entre 3 y 250 m/s"... forzado=False... ok=False` → `HUDTEST FALLIDO`, salida 1 | **Muerde** |
| 4 | Acople | `src/Ors.Core/Physics/DockingRules.cs:32`: `Distance <= DockingRules.MaxDistance` → `Distance >= DockingRules.MaxDistance` (`DistanceOk` invertida dentro de `Evaluate`) | `HUDTEST acople en_rango="Acople: falta -1,0 m" distancia="Acople: en rango" (puertos a 3,200 m)... umbral=False... ok=False` → `HUDTEST FALLIDO`, salida 1 | **Muerde** |
| 5 | Torre | `game/Scripts/Hud.Telemetry.cs:455`: `bool armed = AbortRules.CanAbort(Vessel, out string rejection);` → `... \|\| true` (emite `armada` aunque `CanAbort` falle) | `HUDTEST torre armada="Torre: 1 torre   armada" sin_mando="Torre: 1 torre   armada"... ok=False` → `HUDTEST FALLIDO`, salida 1 | **Muerde** |

## Detalle por línea

### 1. Energía fuera de las ruedas

- **Regla**: la celda de energía depende de `Vessel.PowerCapacity`, no de que la
  nave pueda rodar (`Hud.Telemetry.cs:275-279`).
- **Mutación**: se le agregó a la condición el mismo predicado de ruedas que ya
  usa el bloque `if (wheels > 0)` de `Hud.Telemetry.cs:297`. Es la forma histórica del
  error: la energía vivía dentro del bloque de ruedas.
- **Qué la delata**: el vuelo `batteryVessel` lleva cápsula y batería al 73/120 y
  ninguna rueda. Con la mutación la celda no aparece, `cifra` sale vacía y
  `batteryOk` es falso por `batteryEnergyCells.Length == 2` y por
  `batteryEnergyCells[0] == expectedEnergy`. La prueba no es un simple «existe
  la línea»: compara la cifra con `Vessel.PowerStored/PowerCapacity`.
- **Nota**: la mutación también dejó sin celda de energía el vuelo de piezas,
  que tampoco lleva ruedas, y ese caso siguió en `ok=True`. No es un agujero de
  la regla auditada —la línea de piezas no afirma energía—, pero confirma que la
  única aserción que cubre este comportamiento es la de `energia`.

### 2. Sonda / RCS / Anillo

- **Regla**: la línea `Sonda:` sólo aparece con una pieza `Command`, sin
  tripulación y con generación (`Hud.IsProbeCore`, `Hud.Telemetry.cs:619-622`).
- **Mutación**: `if (hasProbe)` → `if (hasProbe || true)`, es decir, la línea se
  emite en cualquier vuelo.
- **Qué la delata**: `piecesOk` incluye `probeHidden`, que mide el mismo vuelo
  con la sonda desprendida (`SelfTest.Hud.cs:594-596`). Con la mutación la línea
  sigue presente sin la pieza y `probeHidden` es falso.
- **Observación (no aplicada)**: el `GD.Print` de `SelfTest.Hud.cs:617` sólo publica
  `sonda`, `rcs`, `anillo` y `ok`. El campo que falla aquí, `probeHidden`, no
  aparece; el diagnóstico se reduce a ver `ok=False`. No es una prueba sin
  dientes, pero sí una línea de diagnóstico que no señala cuál de las tres
  ausencias se rompió. Bastaría agregar `sonda_oculta={probeHidden}` al `Print`
  para ubicarla sin abrir el código.

### 3. Paracaídas

- **Regla**: el estado publicado sale de `PartInstance.ParachuteDeployed`
  contado por pieza (`Hud.Telemetry.cs:376-390`).
- **Mutación**: `parachutesOpen++` → `parachutesOpen += 0`. La lectura ignora
  la pieza y el estado siempre es plegado; la prueba no se tocó (sigue
  desplegando por `chuteVessel.DeployParachutes`).
- **Qué la delata**: el caso desplegado imprime
  `linea="Paracaidas: 1 plegado   area 6,00 m2   abre entre 3 y 250 m/s"`, con
  lo que `chuteDeployed` falla en `deployedChuteCells[0] == "Paracaidas: 1 desplegado"`
  y `chuteStatesDiffer` falla porque plegada y desplegada dicen lo mismo. El
  `forzado=False` lo confirma: el rojo local de la prueba —que fuerza
  `ParachuteDeployed = false`— ya no distingue nada.

### 4. Acople

- **Regla**: `DockingCheck.DistanceOk` compara contra `DockingRules.MaxDistance`
  y es una de las tres condiciones de `DockingRules.Evaluate`, la misma medición
  que usa `CanDock` y el HUD (`DockingRules.cs:23-32`, `Hud.Marks.cs:182`).
- **Mutación**: `<=` → `>=` en `DistanceOk`. Es la inversión de una de las tres
  condiciones pedida, y se hizo en el núcleo, no en el HUD, para probar que la
  línea lee la regla real.
- **Qué la delata**: con los puertos a 1,0 m el caso «en rango» imprime
  `Acople: falta -1,0 m` (distancia negativa: la cuenta `Distance - MaxDistance`
  del HUD delata la condición invertida) y `dockDistanceLine` falla además con el
  caso de 3,2 m, que ahora dice `Acople: en rango`. El umbral de presentación
  también cae (`umbral=False`) porque el caso de 49 m deja de anunciar lo que
  falta. Ninguna aserción es de forma de texto: todas pasan por
  `DockingCheck` del núcleo.

### 5. Torre

- **Regla**: el estado `armada` depende de `AbortRules.CanAbort`; si el núcleo
  rechaza el aborto, la línea dice `armada, sin poder abortar` y agrega el motivo
  del núcleo (`Hud.Telemetry.cs:433-458`).
- **Mutación**: `bool armed = AbortRules.CanAbort(Vessel, out string rejection);`
  → `AbortRules.CanAbort(Vessel, out string rejection) || true`. La línea dice
  `armada` con la nave sin mando, pero el `rejection` del núcleo todavía se
  calcula (por eso el campo `motivo` sigue imprimiéndose).
- **Qué la delata**: `sin_mando="Torre: 1 torre   armada"` en lugar de
  `armada, sin poder abortar   La nave no responde a los controles:...`. Falla
  `towerBlockedShown` en `blockedTowerCells[1]` y en la longitud 3. `towerOk`
  publica `ok=False` y el cierre es `HUDTEST FALLIDO`.

## Restauración

Al terminar, los cinco `.cs` tocados o medidos volvieron a su hash de partida.
Ningún otro archivo de `game/Scripts/` cambió: se comparó el SHA-256 de los 15
`.cs` antes y después y los 15 coinciden byte a byte.

| Archivo | SHA-256 (antes = después) |
|---------|---------------------------|
| `game/Scripts/Hud.cs` | `AEE7DCDC1454EEE1C484E880AB2ED25C8F479C2DB950A9F3F8893858F01F3DB5` |
| `game/Scripts/SelfTest.cs` | `54A3B74B85A81A95E5BB8CFAAF0486F7CC098F3E43DD10EC146C3B3AEFFBFF57` |
| `src/Ors.Core/Physics/DockingRules.cs` | `89FCC5B90882C1480B463D06F5F9FDEBC175D32AA3456EE1D008CB15BD56F5C9` |
| agregado de los 15 `.cs` de `game/Scripts/` | `8B71AD9357C83713906C0CB16999B292A9A997E26B965A434953A635D34912CC` |

El agregado se tomó concatenando, en orden alfabético de nombre, la línea
`<SHA-256>  <archivo>` de cada `.cs` y aplicando SHA-256 al texto UTF-8
resultante.

La corrida final, ya restaurada y recompilada, terminó en `HUDTEST OK` con
código de salida 0, con `energia`, `piezas`, `paracaidas`, `torre` y `acople`
en `ok=True`.

## Key Learnings

- Las cinco pruebas muerden, y muerden por donde se esperaba: cada mutación de
  producción se ve en la familia `HUDTEST` que la cubre, no sólo en el cierre
  global. El «rojo forzado» local que cada prueba se arma no era la única red;
  las aserciones contrastan contra el núcleo (`DockingRules`, `ParachuteRules`,
  `AbortRules`, `TractionRules`) y no contra una copia del formateo.
- Las tres líneas que dependen de una pieza (sonda, paracaídas, torre) muerden
  por su `*Hidden`/estado, no por la presencia del texto: la prueba mide el
  mismo vuelo con la pieza desprendida o con el estado cambiado. Eso es lo que
  hace que una línea emitida «siempre» o una lectura que ignora la pieza no
  pasen desapercibidas.
- La línea de acople es la única cuya regla vive en el núcleo: invertir
  `DistanceOk` se detecta sin tocar el HUD, lo que confirma que la señal publica
  la medición de `DockingRules.Evaluate` y no un cálculo paralelo.
- Donde el diagnóstico flojea sin que la prueba flojea: `HUDTEST piezas` no
  imprime `probeHidden`, así que una sonda emitida sin la pieza sólo se ve como
  `ok=False`. La aserción existe y muerde; lo que falta es el campo en el
  `Print`.
