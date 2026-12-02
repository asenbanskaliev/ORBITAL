# Item 542 - el plan no sobrevive al relevo

`--fleet-test` suma una linea (`FLEETTEST 5g plan`) y `PRUEBAS.md` queda
invalidado en la fila de la bandera. La cifra de la suite no cambia: no se
agrego ninguna prueba del nucleo (sigue en 1049 casos).

Decision: el plan es del vuelo y no de la nave, igual que los pilotos del 539.
El nodo y la transferencia guardan la orbita y el instante en que se armaron, y
las naves que quedan en la flota siguen avanzando (`Main._Process` llama a
`_fleet.Advance`), asi que un plan guardado por nave describiria una orbita que
ya no existe. La escena tiene un solo canal -un nodo, un plan y una prediccion
para el vuelo activo- y la nave que retoma el mando no lo recupera: lo rearma
con `N` o `Tab` sobre su orbita de hoy. Se limpia en la puerta unica
(`Main.ActivateFlight`), que es la misma que ya soltaba a los pilotos.

Ojo: la fila **ya estaba atrasada** antes de este cambio (no lista `5b`, `5c`,
`5d` ni `7`, que se imprimen desde los items 449, 458 y 440). El fragmento del
539 agrega `5e` a esa misma fila; el `despues` de abajo **ya lo incluye**, asi
que este fragmento reemplaza al del 539 para esa fila: no hay que aplicar los
dos.

`text
archivo: PRUEBAS.md
donde: fila de `--fleet-test` en la tabla de banderas (hoy linea 343)
estado: consumido; el `antes:` ya no existe en el documento y el `despues:` ya esta aplicado. La fila viva trae `5b`, `5c`, `5d`, `5e piloto`, `5f sandbox` y `5g plan`
nota: la escena imprime `FLEETTEST 5g plan nodo=.../ok=True` (`SelfTest.Fleet.cs:926`). La muestra de abajo se transcribio con el prefijo `5f`: el numero vivo es `5g`, porque `5f` es la fila del sandbox del 536
`

## Por que el plan no se guarda por nave

La alternativa era un diccionario por nave con su nodo y su plan. Se descarto
por dos razones medidas en el codigo:

- `ManoeuvreNode` congela un `ConicOrbit` y un instante. La nave que no tiene el
  mando igual avanza con la flota, asi que al volver el nodo apuntaria a una
  orbita y a una hora que ya pasaron: rearmarlo es justamente pulsar `N` sobre la
  orbita de hoy.
- `_prediction` se recalcula desde el estado orbital del vuelo activo cada dos
  segundos; guardarla por nave no tendria lector.

## Verificacion de esta unidad

`text
dotnet test <repo>-worktrees\ors-plan-relevo\Ors.slnx
Correctas! - Con error:     0, Superado:  1049, Omitido:     0, Total:  1049, Duración: 1 s - Ors.Core.Tests.dll (net8.0)

Godot --headless --path <unidad>\game -- --fleet-test
FLEETTEST 5f plan nodo=True/True transferencia=True/True prediccion=True/True vuelta_limpia=True relevo=True ok=True
FLEETTEST OK
`
