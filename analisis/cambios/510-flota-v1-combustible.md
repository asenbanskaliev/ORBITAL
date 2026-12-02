# Fragmentos del item 510

archivo: TODO.md
donde: ítem 510 de la lista
antes: - [ ] 510. **Una partida v1 abierta por la puerta de flota pierde el combustible** (REVISION-509 #1): `Restore` reescribe cada nave con `ToJson`, `LegacyFuel` solo tiene setter y el escalar `Fuel` no se emite, asi que el relector toma 0. La prueba de compatibilidad no escribe el escalar, por eso no lo ve. Corregir el escritor o el lector y probar el caso con el `Fuel` escalar. ARCHIVOS: `src/Ors.Core/Persistence/`, `tests/`. PRUEBAS: 1.
despues: - [x] 510. **Una partida v1 abierta por la puerta de flota pierde el combustible** (REVISION-509 #1): corregido el escritor, `PartSave.LegacyFuel` vuelve a emitir el escalar cuando la pieza no tiene mapa de recursos (`SaveGame.cs:45-60`). Prueba nueva `FleetCompatibilityTests.UnaPartidaV1ConElEscalarFuel_SeAbrePorLaPuertaDeFlotaSinPerderCombustible`, con el archivo v1 literal. Suite 1026 → 1027; `--fleet-test` y `--save-test` en verde. ARCHIVOS: `src/Ors.Core/Persistence/SaveGame.cs`, `tests/Ors.Core.Tests/FleetCompatibilityTests.cs`, `analisis/cambios/`. PRUEBAS: 1.
comando: dotnet test

archivo: analisis/PRUEBAS-DIENTES-PERSISTENCIA.md
donde: fila S15 de la tabla (la cita de linea ya era vieja antes del 510; el 510 la corre otros seis renglones)
antes: | S15 | `SaveGame.cs:484-489` | partida v1: el combustible sale del escalar heredado | `part.Fuel = 0.0;` | FALLÓ en `ResourceSaveTests.cs:92`: `Values are not within 9 decimal places` | muerde |
despues: | S15 | `SaveGame.cs:1011-1016` | partida v1: el combustible sale del escalar heredado | `part.Fuel = 0.0;` | FALLÓ en `ResourceSaveTests.cs:92`: `Values are not within 9 decimal places` | muerde |
comando: dotnet test --filter "FullyQualifiedName~ResourceSaveTests"

Nota: el resto de las filas de `PRUEBAS-DIENTES-PERSISTENCIA.md` citan lineas
que el 502 y el 507 ya habian movido; esta unidad solo confirma que la columna
de lineas de ese archivo esta muerta en bloque y no arregla una fila sola.
