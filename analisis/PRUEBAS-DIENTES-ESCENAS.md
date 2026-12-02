# Pruebas de dientes: las cinco banderas de escena (ítem 137)

Cada bandera se audita con **una** mutación mínima del núcleo: se aplica, se
recompila con `dotnet build Ors.slnx` y se corre **sólo** esa bandera con
`Godot_v4.7.2-stable_mono_win64_console.exe --headless --path game -- <bandera>`.
Después se restaura y se confirma `OK`.

**Resultado del ítem 137: 3 de 5 muerden.** `--abort-test` y `--eva-test` siguen verdes con la
regla rota; abajo está la aserción que falta en cada una.

## Tabla

| # | bandera | mutación (archivo:línea) | corrida | veredicto |
|---|---------|--------------------------|---------|-----------|
| 1 | `--node-test` | `ManoeuvreNode.cs:65` — la órbita resultante se calcula con `state.Velocity - deltaVelocity` en vez de `+` (el nodo prograde pasa a retrógrado) | `NODETEST dv=400 apoapsis_antes=100000 apoapsis_despues=100000 quema=21,3s en 87s` / `NODETEST FALLIDO` (exit 1) | muerde |
| 2 | `--burn-test` | `BurnAutopilot.cs:157` — el delta-v acumulado se cuenta a la mitad (`acceleration * deltaTime * 0.5`), así el corte del motor llega tarde | `BURNTEST fase=Done aplicado=150/150 m/s apoapsis_plan=314798 apoapsis_real=722923 error=64,81 %` / `BURNTEST FALLIDO` (exit 1) | muerde |
| 3 | `--abort-test` | `AbortRules.cs:120` — `ExhaustSpeed` de `40.0` a `0.0`: el LES queda sin impulso | `ABORTTEST torre=True piezas_unidas=4->1 sueltas=3 escombros=3 masa=4,00/4,00 empuje=120,0->0,0` / `ABORTTEST OK` (exit 0) | **no muerde** |
| 4 | `--eva-test` | `EvaRules.cs:45` — `PropellantBurnRate` de `5.0` a `2.5`: la mochila dura el doble | `EVATEST cuerpo=Moon salida=True propelente=100,0->0,0 giro=1,477 desplazamiento=1,760` / `EVATEST OK` (exit 0) | **no muerde** |
| 5 | `--mixed-test` | `Vessel.cs:1415` — en el bloque `SolidFuel` de `SetEngines` se agrega `part.EngineOn = on;` antes del `continue;`: el booster sólido obedece la orden de apagado | `MIXEDTEST 1 booster encendido=True empuje=60,0 etapa=0/0 sigue_quemando=False liquido_obedecio=True ok=False` / `MIXEDTEST FALLIDO` (exit 1) | muerde |

## Las que no muerden

### `--abort-test`: falta afirmar el impulso

La prueba comprueba torre, empuje previo, desprendimiento, motores apagados,
cápsula sola y segundo aborto rechazado (`game/Scripts/SelfTest.Flight.cs:235-259`),
pero nunca mira `abort.EscapeDeltaV` ni la velocidad ganada: con el impulso en
cero las seis condiciones siguen siendo verdaderas.

Aserción que falta, entre `sim.Abort` (`SelfTest.Flight.cs:231`) y el cálculo de
`accepted`:

`csharp
Vec2d velocityBeforeAbort = sim.RigidBody.Velocity;   // antes de sim.Abort...
bool escapeOk = abort.EscapeDeltaV > 0.0
                && System.Math.Abs((sim.RigidBody.Velocity - velocityBeforeAbort).Magnitude
                                   - abort.EscapeDeltaV) < 1e-6;
`

(el patrón ya existe en `--mixed-test`, `SelfTest.Flight.cs:703-705`, incluida la
dirección en el eje del morro).

### `--eva-test`: falta un valor absoluto de consumo

`expectedBurn` se calcula con las **mismas** constantes que la regla
(`SelfTest.Flight.cs:365-366`), así que cualquier cambio de ritmo mueve los dos
lados de la igualdad y `burnedOk` sigue siendo cierto. La columna impresa no
ayuda: `propelente=100,0->0,0` lo fija el bucle de agotamiento
(`SelfTest.Flight.cs:371-376`), que vacía la mochila pase lo que pase.

Aserción que falta: comparar contra un número literal, no contra la constante.

`csharp
const double expectedBurn = 18.0;   // (5 × 120 + 3 × 100) × 0,02 s
bool burnedOk = System.Math.Abs(burned - expectedBurn) < 1e-6;
`

Además la bandera nunca vuelve a la nave, así que `MaxReturnDistance`
(`EvaRules.cs:30`, el límite de la cuerda al reingreso) no tiene ninguna
aserción en ella: no hay llamada a `CanReturn` ni a `Return` en
`SelfTest.Flight.cs:290-409`.

## Estado del árbol

Mutaciones restauradas; 111 archivos `.cs` de `src/` y `game/Scripts/` con el
mismo hash agregado antes y después (SHA-256 del listado
`hash + ruta`): `69CDD79E41C9AB435B89381B55453F0272908F8D22006331C102D8A4F67A4D6C`.
Las cinco banderas dan `OK` con el árbol restaurado. Los únicos archivos nuevos
son los `obj/` que genera la compilación, ya ignorados por `.gitignore:3`.

## Key Learnings

- El mutante que sobrevive delata una aserción **autorreferencial**: `--eva-test`
  deriva el consumo esperado de la misma constante que implementa la regla, así
  que sólo puede detectar el agotamiento, no el ritmo.
- `--abort-test` verifica el desprendimiento pero no el impulso del LES; el
  impulso sólo está cubierto de rebote por `--mixed-test`.
- Una mutación de una línea en `Vessel.SetEngines` (el `continue;` del bloque
  sólido) alcanza para matar `--mixed-test`: la regla "el sólido no se apaga"
  tiene dientes.

## Corrección del 29/11/2026 (padre)

Los ítems 139 y 140 agregaron las aserciones que este informe pedía, y desde entonces las dos banderas muerden: con `ExhaustSpeed` a 0 la salida dice `escape=0,00/5,00 m/s` y falla; con `PropellantBurnRate` a la mitad dice `consumo=12,00/18,00` y falla; con la cuerda a 30 m, `vuelve_lejos=True` y falla. Las filas 3 y 4 de la tabla quedan como registro de la auditoría original.
