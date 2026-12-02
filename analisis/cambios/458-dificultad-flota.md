# 458 — la dificultad de vuelo llega a todas las naves de la flota

## Punto unico elegido y por que

La dificultad vive en la flota (`VesselFleet.Difficulty`, un `FlightDifficulty`
con calor, paracaidas y tolerancia de aterrizaje). `Main.ApplySettings` la
escribe una sola vez (`Main.ApplyFlightSettings`) y la flota la copia en cada
simulador al incorporarlo (`Add` y `Adopt`).

Por que ahi y no en cada llamador: `Adopt` y `Add` son las dos unicas puertas por
las que un simulador entra en la flota, y por ellas pasan tambien el arranque
(`Main.cs:193-201`), la carga con F9 (`Main.cs:3648`), la reversion
(`Main.cs:3326`) y el modulo de la tecla Y (`Main.cs:2635`, via `Add`). Con
el valor en la flota, ninguna de esas rutas necesita acordarse de aplicarlo. El
relevo con `C` no reaplica nada: la nave ya lo trae de su alta, que es lo que
evita el bucle y la cascada.

`landingTolerance` entra en el mismo perfil porque la tercera linea del bloque
(`Main.cs:398` antes de esta unidad) tenia el mismo defecto: la nave adoptada
aterrizaba con tolerancia nominal mientras la activa usaba la de la carrera.

## Mediciones

Rojo (con la puerta escribiendo solo el simulador activo):

`text
FLEETTEST 5d dificultad preset=Hard calor=x0,80/x1,00 paracaidas=x0,43/x1,00 relevo=Dificil 2 tras_relevo=x1,00/x1,00 ok=False
FLEETTEST FALLIDO
`

Verde (misma escena, misma corrida):

`text
FLEETTEST 5d dificultad preset=Hard calor=x0,80/x0,80 paracaidas=x0,43/x0,43 relevo=Dificil 2 tras_relevo=x0,80/x0,43 ok=True
FLEETTEST OK
`

Con el preset en Dificil y el ajuste del jugador del paracaidas en 0,50: calor
0,80 (preset solo) y paracaidas 0,43 (0,50 x 0,85). La segunda nave del alta y la
que queda activa despues del relevo con `C` tienen los dos valores de la primera.

## Fragmento de documentacion

Aplicar **despues** del fragmento de `449-arranque-mundo-flota.md` sobre la misma
fila; el ancla de abajo existe igual en la fila vigente y en la que deja el 449.

`text
archivo: PRUEBAS.md
donde: tabla de banderas (linea 312) y tabla de rendimiento (linea 545), fila de `--fleet-test`
antes: `FLEETTEST 6 mapa naves=<n>/<n> activa=<n> tenues=<n> separadas=<bool> ok=<bool>`, y el cierre `FLEETTEST OK`/`FLEETTEST FALLIDO` |
despues: `FLEETTEST 5d dificultad preset/calor/paracaidas/relevo/tras_relevo/ok`, `FLEETTEST 6 mapa naves=<n>/<n> activa=<n> tenues=<n> separadas=<bool> ok=<bool>`, y el cierre `FLEETTEST OK`/`FLEETTEST FALLIDO` |
comando: Godot --headless --path game -- --fleet-test
`

No cambia la cifra del nucleo: la prueba es de escena. Medido en este arbol,
`dotnet test` da 958 casos antes y despues (el encargo decia 955: la cifra de la
tanda ya habia crecido).
