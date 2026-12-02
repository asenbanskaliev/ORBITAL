# Item 539 - el relevo suelta el piloto automatico

`--fleet-test` suma una linea (`FLEETTEST 5e piloto`) y `PRUEBAS.md` queda
invalidado en la fila de la bandera.

Ojo: esa fila **ya estaba atrasada** antes de este cambio: no lista `5b`, `5c`,
`5d` ni `7`, que se imprimen desde los items 449, 458 y 440. El `despues` de
abajo agrega solo `5e`; las otras cuatro siguen sin documentar y quedan
anotadas como riesgo de esta unidad, no se arreglan aca.

`text
archivo: PRUEBAS.md
donde: fila de `--fleet-test` en la tabla de banderas de escena (linea 336)
antes: `FLEETTEST 6 mapa naves=<n>/<n> activa=<n> tenues=<n> separadas=<bool> ok=<bool>`, y el cierre `FLEETTEST OK`/`FLEETTEST FALLIDO` |
despues: `FLEETTEST 5e piloto ascenso=<bool>/<bool> quema=<bool>/<bool> transferencia=<bool>/<bool> anterior_quieta=<bool> relevo=<bool> ok=<bool>`, `FLEETTEST 6 mapa naves=<n>/<n> activa=<n> tenues=<n> separadas=<bool> ok=<bool>`, y el cierre `FLEETTEST OK`/`FLEETTEST FALLIDO` |
comando: Godot... --headless --path game -- --fleet-test
`
