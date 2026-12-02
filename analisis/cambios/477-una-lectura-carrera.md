# Fragmento de documentacion — item 477

Una sola lectura de la carrera. La tolerancia de aterrizaje y la economia del
vuelo salen ahora del mismo estado.

`text
archivo: PRUEBAS.md
donde: fila de `--career-test` en la tabla "Autotest | Lineas" (linea 307), final de la fila
antes:... 3 instancias de ObjectDB filtradas) |
despues:... 3 instancias de ObjectDB filtradas), `CAREERTEST lectura tolerancia=<v> tolerancia_ve=<bool> economia_ve=<bool> fondos=<n> mejoras_rotas=<bool> carrera_nueva=<bool>` (la tolerancia que hereda la flota y la economia que paga los vuelos salen de una sola lectura de carrera y mejoras: con el aterrizaje de precision comprado las dos mitades lo ven, un `mejoras.json` roto deja la carrera sin mejoras y avisa, y una carrera nueva no hereda compras) |
comando: Godot... --headless --path game -- --career-test
`

## La unidad

- Punto unico de lectura: `Main.LoadCareerProgress(careerPath, upgradePath, out notice)`,
  en `game/Scripts/Main.cs`. Lee `carrera.json` y, si la carrera existia, asocia
  `mejoras.json`; devuelve un solo `CareerState`.
- Reparto: `Main.LoadCareer` envuelve ese estado en `FlightIncome` (economia) y
  `Main.ApplySettings` le pasa `_income.Career` a `Main.ApplyFlightSettings`
  (tolerancia de aterrizaje de toda la flota). Antes la tolerancia leia los dos
  archivos por su cuenta y la economia solo la carrera.
- `Main.ApplyFlightSettings` recibe el estado de carrera y no el multiplicador ya
  resuelto: no queda un parametro donde colar otra lectura.
- Cifras: no cambia ninguna. La tolerancia con la mejora comprada sigue siendo
  1,5 (`PrecisionLandingRules.ToleranceBoost`); los fondos, el premio (198) y el
  archivo `carrera.json` que escribe el vuelo quedan igual, porque
  `CareerState.ToJson` no guarda mejoras y `CareerUpgrades.FromJson` solo asocia
  la tabla lateral.
- Cambio observable: un `mejoras.json` ilegible en vuelo ahora avisa
  ("Se vuela sin mejoras") en vez de bajar la tolerancia en silencio. La
  tolerancia numerica es la misma que antes (nominal, 1,0).
