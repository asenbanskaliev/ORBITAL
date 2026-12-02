# 484 — La escena 5c recorre el literal del 469

## Decision

**El literal de la flota anterior al 439 pasa a `FleetSaveService` y la escena
`--fleet-test` lo escribe como archivo en vez de armar la forma con
`Capture`.** Razon: `Capture` produce el sobre de hoy —mundo en la raiz— y mover
el bloque a la nave a mano prueba la forma, no los bytes que habia en disco. Un
campo o una version distinta en un archivo real era invisible para la escena.

- Dueno unico: `FleetSaveService.LegacyWorldPerVesselJson` (`FleetSave.cs`).
  `FleetSaveTests` lo aliasa (`LegacyFleetJson`) y `SelfTest.Fleet.cs` lo escribe
  en `oldFleetPath`; ninguno copia el texto.
- El literal conserva `Version: 2` en la raiz y `3` por nave, con el mundo
  Easy/135791 por nave. El arranque devuelve Easy/135791; el 4242 del resto de 5c
  solo puede salir del escritor actual.
- Es `public const` porque `Ors.Game` es otro ensamblado y no hay
  `InternalsVisibleTo`: exponerlo es la unica forma de compartirlo sin dejar dos
  duenos del fixture.

## Prueba

Mutacion: comentar `MigrateWorldToEnvelope(file);` en `FleetSave.cs`. La escena
publica `FLEETTEST 5c arranque archivo=Easy/135791 flota=Normal/0... ok=False` y
`FLEETTEST FALLIDO` (salida 1). Restaurada la migracion:
`flota=Easy/135791... ok=True`, `FLEETTEST OK`.

## Documentacion

`PRUEBAS.md` no cambia: las filas de `--fleet-test` (lineas 312 y 545) enumeran
`FLEETTEST 1` a `6` y no publican la linea `5c`, que conserva sus nombres de
campo (`archivo/flota/sobre/version_futura/rechazo/individual/nueva/archivo_borrado/ok`).
