# Pruebas con dientes: banderas de escena de la carrera

Auditoría por mutación de las dos banderas de escena de la economía, ítem 130 de
`TODO.md`: `--career-test` (`RunCareerTest`, `SelfTest.World.cs:658`) y
`--editor-test` (`RunEditorSelfTest`, `Editor.cs:92`). Nunca habían pasado por
una mutación.

Una bandera **muerde** si sale con código 1 al neutralizar la regla que dice
verificar. Si sigue en `OK`, existe, corre y no mide nada.

## Método

Por cada mutación: cambio mínimo en el código → `dotnet build Ors.slnx` →
**sólo** esa bandera en headless →
`Godot_v4.7.2-stable_mono_win64_console.exe --headless --path game [res://Scenes/Editor.tscn] -- --<bandera>`
→ se anota la línea que delata → se restaura y se confirma verde otra vez. La
suite de `dotnet test` no se ejecutó.

Árbol de partida y de cierre idéntico: hash agregado de los 111 `.cs` de `src/`
y `game/Scripts/` (sin `bin/` ni `obj/`) =
`6B89D798F8F3D2486A99049DC931CFB57106AECFE3A3C211A9357D1C03AC8D33`, antes y
después. `git status --short` vacío.

## Resultado

**Cuatro de las cinco muerden.** La cuarta (`MissionReward` con un fijo distinto)
sigue verde: el autotest compara el premio contra la misma propiedad que muta.

| # | bandera | mutación (archivo:línea) | corrida | veredicto |
|---|---------|--------------------------|---------|-----------|
| 1 | `--career-test` | `game/Scripts/FlightIncome.cs:88`: `if (reward > 0.0)` → `if (reward < 0.0)`, el pago no se acredita | `CAREERTEST inicio=1200 plataforma=0 premio=196 … saldo=1200 misiones=0 … pago=False guardado=False` + `CAREERTEST FALLIDO`, exit 1 | **Muerde** |
| 2 | `--career-test` | `FlightIncome.cs:68`: `_wasLanded = flight.Mode is FlightMode.Landed or FlightMode.Splashed;` → `_wasLanded = false;` y `FlightIncome.cs:82`: sin `&& _airborne`; paga en el primer fotograma apoyado | `CAREERTEST … plataforma=196 premio=196 … saldo=1788 misiones=3 apoyo_sin_premio=False cambio_sin_premio=False` + `CAREERTEST FALLIDO`, exit 1 | **Muerde** |
| 2b | `--career-test` | *(extra)* sólo `FlightIncome.cs:82`: sin `&& _airborne`; cae la guarda de despegue de 1000 m | `CAREERTEST … plataforma=0 … pago=True guardado=True` + `CAREERTEST OK`, exit 0 | **Siguió verde** |
| 3 | `--career-test` | `src/Ors.Core/Career/CareerRules.cs:164`: `if (!career.TrySpend(price))` → `if (price < 0)`; la compra no descuenta | `CAREERTEST compra=engine_hawk precio=435 saldo=1396 descontado=False` + `CAREERTEST FALLIDO`, exit 1 | **Muerde** |
| 4 | `--career-test` | `CareerRules.cs:198-202`: `MissionReward` devuelve `500.0` fijo antes de calcular | `CAREERTEST … premio=500 … saldo=1700 misiones=1 … pago=True guardado=True` + `CAREERTEST OK`, exit 0 | **Siguió verde** |
| 5 | `--editor-test` | `src/Ors.Core/Career/UpgradeRules.cs:75-85`: sin `TrySpend` y sin `Unlock` de `UnlockedParts`, conserva `Record` en `:87` | `EDITORTEST tienda abierta=True cerrada=True compradas=6/6 archivo=True releidas=6 estado=True fondos=10001200` (la tienda pasa) y después `EDITORTEST FALLIDO: estructura: Falta un modulo de mando…; tutorial: valid; catalogo: la paleta no expone o no guarda alguna pieza`, exit 1 | **Muerde, por el catálogo y no por la tienda** |

## Las que no muerden

### 4. `MissionReward` con un fijo distinto

El autotest no ancla la cifra: compara contra la misma propiedad que se muta.

`csharp
// SelfTest.World.cs:770-772
bool paid = reward == CareerRules.MissionReward
            && System.Math.Abs(fundsAfterReward - (start + reward)) < 1e-6
            && career.CompletedMissions == 1;
`

Con `MissionReward` en 500 fijo, `reward` vale 500, el saldo vale 1200 + 500 y la
misión cuenta 1: las tres condiciones se cumplen. La línea que lo delata se
imprime (`premio=500`), pero nadie la compara (`SelfTest.World.cs:794-798`).

**Aserción que faltaría.** El literal que hoy produce el catálogo:

`csharp
bool rewardAnchored = System.Math.Abs(reward - 196.0) < 1e-6;
`

y sumarla a `ok` (`SelfTest.World.cs:802`). Es el número que ya fijan
`CareerTests.PremioDeMision_…`; la bandera lo imprime y no lo exige.

### 2b. La guarda de despegue de `FlightIncome`

Quitar sólo `&& _airborne` (`FlightIncome.cs:82`) deja la bandera en `OK`. La
guarda de apoyo inicial (`:68` más `!_wasLanded`) tapa el caso: la nave que se
toma ya posada no paga, y la de aterrizaje de la prueba baja desde 1100 m, así
que `_airborne` ya está en `true` por altura y el flag nunca lo usa para decidir.
Sin la guarda de 1000 m, un salto que no se separa del suelo paga premio completo
y nadie lo nota.

**Aserción que faltaría.** Un tercer caso en `RunCareerTest`: cápsula tomada
posada, elevada 200 m sobre el terreno y soltada; al volver a `Landed`, el
observador tiene que devolver 0 y el saldo no moverse.

`csharp
bool hopQuiet = income.Observe(hopSim) == 0.0
                && System.Math.Abs(career.Funds - fundsAfterReward) < 1e-6;
`

Con `_airborne` fuera de la condición, ese salto paga 196 y la línea del premio
del salto lo delata.

## La que muerde por otro lado

### 5. La tienda del editor no mide ni el descuento ni el desbloqueo

La mutación de `UpgradeRules.Buy` deja **verdes** todas las comprobaciones de la
tienda: `compradas=6/6`, `archivo=True`, `releidas=6`, `estado=True`. El
`FALLIDO` sale después, porque las nueve piezas que entregan las mejoras nunca se
desbloquearon y el editor no puede armar la nave (`estructura`, `tutorial`,
`catalogo`).

La razón está en la comprobación del saldo (`Editor.cs:396`):

`csharp
bool statusShowsFunds = status.Contains($"Fondos: {_career.Funds:0}");
`

La línea de estado se compara contra el saldo real, así que con `fondos=10001200`
—sin descontar los 2900 de las seis mejoras— también da `true`. Es circular: no
fija una cifra, sólo que el texto coincida con el número.

**Aserción que faltaría**, tomada antes del bucle de compras:

`csharp
double before = _career.Funds;                       // 10 001 200
//... bucle de compras...
double spent = UpgradeTree.All.Sum(u => u.Cost);     // 2900
bool deducted = System.Math.Abs(_career.Funds - (before - spent)) < 1e-6;
`

Con el descuento neutralizado el saldo queda en `before` y esa igualdad falla,
sin depender de que el catálogo posterior se caiga.

## Key Learnings

- De las cinco mutaciones pedidas, cuatro muerden. La que no muerde es la del
  premio, y no por descuido de la prueba sino por construcción: `--career-test`
  compara `reward == CareerRules.MissionReward` (`SelfTest.World.cs:770`), es
  decir la salida contra la misma regla que se muta. El valor sólo lo ancla el
  núcleo (`CareerTests`), no la escena.
- El `--editor-test` detecta la compra que no desbloquea por el catálogo del
  final, no por la tienda: su verificación de saldo compara la línea de estado
  contra el saldo real (`Editor.cs:396`) y por eso pasa con cero créditos
  descontados. Una verificación circular se lee como cobertura y no lo es.
- Las guardas dobles se tapan entre sí: `!_wasLanded` y `_airborne`
  (`FlightIncome.cs:82`) protegen el mismo síntoma desde dos lados, y la prueba
  sólo ejerce el caso que las dos cubren. Quitar una sola deja la bandera en
  verde (`2b`), así que la mitad del predicado que exige superar 1000 m no tiene
  quien la defienda.
