# 569 — el podado de la bitácora de la flota tiene sonda

Ítem 569, hallazgo #8 de `analisis/REVISION-535.md`, segunda mitad. El primer
podado —el del panel, `Hud.LogRowLimit`/`Hud.LogEventLimit`— quedó medido en
`analisis/cambios/566-podado-bitacora.md`. Este es el otro:
`Main.ForgetLogsOutsideFleet` descartaba el historial de la nave que sale de la
flota y ninguna prueba lo medía, porque `_logs` es privado de `Main`
(`Main.cs:107`).

## Qué descarta

Por **referencia al `FlightSimulator`**, no por id ni por nombre: el mapa está
indexado por simulador. El criterio está en `Main.cs:3865-3868` y son dos
condiciones juntas:

- `!ReferenceEquals(logged, active)` (`Main.cs:3866`): el vuelo que toma el mando
  nunca pierde su bitácora, aunque la flota todavía no lo liste.
- `!_fleet.Vessels.Any(vessel => ReferenceEquals(vessel, logged))`
  (`Main.cs:3867`): lo que sigue en la flota conserva la suya.

`:3870-3873` quita las que caen en las dos. Lo llama `ActivateFlight`
(`Main.cs:3826`), que es la única puerta que cambia de vuelo, así que el podado
corre en el arranque, el relevo con `C`, revertir al lanzamiento y cargar
partida.

## La sonda

`Main.LoggedVessels` (`Main.cs:3886-3887`) es la única puerta nueva: devuelve
**nombres** de las naves con bitácora, no el diccionario. `FleetLogPrune`
(`SelfTest.Fleet.cs`, línea `FLEETTEST 5h`) recorre las puertas del jugador
—`Main.CycleFleetToNext` + `Main.HandleFleetOutcome` para `C`,
`Main.InstallFlightScene` para la carga— en tres actos:

1. Flota de tres naves, las tres toman el mando una vez. La del medio sale con
   `VesselFleet.Remove` —el mismo camino que usa el acople— y `C` cambia el mando:
   quedan las dos de la flota.
2. Se carga otra partida: la flota se rearma con la nave del archivo y los
   historiales de la anterior no vuelven a pedirse.
3. La flota se queda sin la nave que tiene el mando y el vuelo cambia de mando
   igual: el que toma el mando conserva su bitácora **con las muestras que ya
   tenía** (el observable es `Hud.Telemetry.Samples.Count`).

Tres naves y no dos: con dos, «podar lo que no está en la flota» y «podar lo que
no es la activa» dejan la misma lista y la prueba no distinguiría los criterios.

| mutación aplicada | línea observada |
|---|---|
| ninguna (verde) | `FLEETTEST 5h bitacora tras_salida=Bitacora-tres+Bitacora-uno tras_carga=Bitacora-carga activa_conserva=True muestras=1 ok=True` |
| sin la llamada a `ForgetLogsOutsideFleet` (`Main.cs:3826`) | `tras_salida=Bitacora-dos+Bitacora-tres+Bitacora-uno tras_carga=Bitacora-carga+Bitacora-dos+Bitacora-tres+Bitacora-uno activa_conserva=True muestras=1 ok=False` → `FLEETTEST FALLIDO` |
| criterio sin el filtro de la flota (`Main.cs:3867` fuera: sólo se respeta la activa) | `tras_salida=Bitacora-tres tras_carga=Bitacora-carga activa_conserva=True muestras=1 ok=False` → `FLEETTEST FALLIDO` |
| criterio sin la guarda de la activa (`Main.cs:3866` fuera) | `tras_salida=Bitacora-tres+Bitacora-uno tras_carga=Bitacora-carga activa_conserva=False muestras=0 ok=False` → `FLEETTEST FALLIDO` |

La tercera fila es la que justifica el acto 3: sin la guarda, el vuelo que toma
el mando se queda con una bitácora recién creada y pierde sus muestras.

## Fragmento para el padre

`text
archivo: PRUEBAS.md
donde: fila de `--fleet-test` en la tabla de banderas (hoy línea 343), entre `FLEETTEST 5g` y `FLEETTEST 6`
antes: `FLEETTEST 5g plan nodo=<bool>/<bool> transferencia=<bool>/<bool> prediccion=<bool>/<bool> vuelta_limpia=<bool> relevo=<bool> ok=<bool>`, `FLEETTEST 6 mapa naves=<n>/<n> activa=<n> tenues=<n> separadas=<bool> ok=<bool>`
despues: `FLEETTEST 5g plan nodo=<bool>/<bool> transferencia=<bool>/<bool> prediccion=<bool>/<bool> vuelta_limpia=<bool> relevo=<bool> ok=<bool>`, `FLEETTEST 5h bitacora tras_salida=<texto> tras_carga=<texto> activa_conserva=<bool> muestras=<n> ok=<bool>`, `FLEETTEST 6 mapa naves=<n>/<n> activa=<n> tenues=<n> separadas=<bool> ok=<bool>`
comando: Godot... --headless --path game -- --fleet-test
`

## Lo que no se tocó

- `Hud.Log.cs`, `SelfTest.Hud.cs`, `src/`, `tests/`, `tools/`: el podado y el
  núcleo ya hacían lo que la sonda mide.
- `PRUEBAS.md` y `docs/`: los aplica el padre en una sola pasada.

estado: consumido en PRUEBAS.md:343.
