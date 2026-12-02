# HUD: qué líneas se dibujan y nadie comprueba su redacción

Barrido del 29/11/2026 (ítem 356). Objeto: cada renglón que emite `Hud*.cs`
—telemetría, marcas y franja de controles— y la pregunta de si alguna escena
afirma su **texto literal**. `--hud-test` mide ancho, alto, aparición y
desaparición; eso deja pasar un cambio de palabra sin que nada se ponga rojo.

Resultado: **41 sitios de formato** en `Hud*.cs` (31 en `Hud.Telemetry.cs`, 5 en
`Hud.Marks.cs`, 5 en `Hud.cs`) que dibujan **56 variantes de renglón** al contar
las mutuamente excluyentes (órbita sí/no, destrucción por calor o por impacto,
paracaídas plegado/desplegado, torre armada/usada, carenado puesto/separado, las
cuatro de acople y las 12 palabras de fase). De esas variantes, **13 no tenían
ninguna aserción de texto** y **9 sólo una parcial** (forma, no palabras).

La cifra de «36 líneas» del encargo cuenta 34 de `Hud.Telemetry.cs` +
`Hud.Marks.cs` y 2 de la franja; no coincide con el código de hoy por el mismo
motivo que ya documenta `HUD-INALCANZABLE.md:217-222`: el conteo creció con las
líneas de pieza.

## Inventario: línea → ¿texto afirmado?

`sí` = la escena compara el renglón (o sus celdas) contra un literal.
`parcial` = compara forma o una subcadena, no la redacción completa.
`no` = sólo entra en la medición de ancho y en el barrido de acentos.

### `Hud.Telemetry.cs`

| renglón | sitio | afirmado | dónde |
|---|---|---|---|
| `Altura …` | `:141` | **sí** | `Hud.AltitudeLine`, `SelfTest.Hud.cs:1611` (m) y `:1629` (km) |
`

`text
| `Velocidad … (vertical … horizontal …)` | `:149` | **no** | — |
| `sin orbita` | `:33` | **sí** | `Hud.OrbitLine`, `SelfTest.Hud.cs:1614` |
`

`text
| `apoapsis … periapsis …` | `:33` | **sí** | `Hud.OrbitLine`, `SelfTest.Hud.cs:1644` |
`

`text
| `Combustible … masa … delta-v …` | `:152-153` | **no** | — (ver ítem 356) |
| `Etapa n/N empuje max … empuje/peso …` | `:160-162` | parcial | `StageLineNamed`, `SelfTest.Hud.cs:2065` |
| `Modo … tiempo x…` (+ marcas) | `:167` | parcial | `ModeLineNamed`, `SelfTest.Hud.cs:2085`: afirma `Modo `, `tiempo x` y que no haya paréntesis, **no** la palabra de estado |
| `Temperatura … / tolerancia …` | `:65-66` | **no** | — |
| `SOBRECALENTAMIENTO: … supero su tolerancia` | `:51` | **no** | — |
| `IMPACTO A … m/s: la nave se destruyo` | `:52` | **no** | — |
| `Nodo en … prograde … radial … quema …` | `:73-77` | **sí** | `Hud.NodeLine`, `SelfTest.Hud.cs:1650` |
`

`text
| `Destino …: dv … viaje … ventana/sin ventana proxima` | `:85-95` | **sí** | `Hud.TransferLine`, `SelfTest.Hud.cs:1663` |
`

`text
| `Destino …: sin plan (motivo)` | `:109` | **sí** | `Hud.NoPlanLine`, `SelfTest.Hud.cs:1682` |
`

`text
| `Piloto …: … error de punteria` | `:125-127` | parcial | `SelfTest.Hud.cs:1394`: sólo `Piloto en espera` |
| `Transferencia …: …` | `:133-134` | parcial | `SelfTest.Hud.cs:1395`: sólo `esperando ventana` |
| `Mision: altura max …` | `:132-137` | **sí** | `Hud.MissionLine`, `SelfTest.Hud.cs:1723` |
`

`text
| `Booster solido …` | `:248` | sí | `SelfTest.Hud.cs:731`, `:742`, `:758` |
| `Globo: sustentacion …` | `:296` | sí | `SelfTest.Hud.cs:500-506` |
| `Energia: … unidades generacion …` | `:309-310` | sí | `SelfTest.Hud.cs:446`, `:596` |
| `Ruedas: traccion … tf …` | `:360` | parcial | `SelfTest.Hud.cs:561`: la cifra y la unidad son literales; el estado (`sin contacto`, `sin mando`, `sin energia`, `traccionando`, `detenidas`) no |
| `Aletas: … kNm …` | `:393` | parcial | `SelfTest.Hud.cs:393`: etiqueta y `alabeando izq`; `sin aire`, `neutras`, `alabeando der` no |
| `Paracaidas: n plegado … abre entre …` | `:431-434` | sí | `SelfTest.Hud.cs:834` |
| `Paracaidas: n desplegado … apertura …` | `:450` | sí | `SelfTest.Hud.cs:839` |
| `Torre: … armada / armada, sin poder abortar` | `:490`, `:497` | sí | `SelfTest.Hud.cs:922`, `:937` |
| `Torre: … usada o desprendida` | `:502` | sí | `SelfTest.Hud.cs:951` |
| `Carenado: n puesto … separa a …` | `:538-539` | sí | `SelfTest.Hud.cs:1001`, `:1016` |
| `Carenado: separado  se separo a …` | `:543` | sí | `SelfTest.Hud.cs:1025` |
| `Sonda: masa … genera …` | `:569` | sí | `SelfTest.Hud.cs:639` |
| `RCS: … propulsor empuje … autoridad … combustible etapa …` | `:605-607` | sí | `SelfTest.Hud.cs:648` |
| `Anillo: giro … gravedad …` | `:630` | sí | `SelfTest.Hud.cs:667` |
| `EVA …: propelente … rumbo …` | `:631-635` | **sí** | `Hud.EvaLine`, `SelfTest.Hud.cs:1619` |
`

Tabla «Las que quedan fuera, y por qué»: las siete filas de estos renglones ya
no aplican y se borran.

`text
| `Fondos: n creditos` | `:188` | sí | `SelfTest.Hud.cs:355` |

### `Hud.Marks.cs`

| renglón | sitio | afirmado | dónde |
|---|---|---|---|
| `Descenso: … m/s   terminal … m/s   estado` | `:268` | sí | `DescentLineNamed`, `SelfTest.Hud.cs:2039` (incluye los cuatro estados) |
| `   [piloto automatico]` | `:23` | sí | `HudAutopilotMark`, `SelfTest.Hud.cs:1301` |
| `   [anclada]` | `:34` | sí | `HudAnchorMark`, `SelfTest.Hud.cs:1299` |
| `   [dano: pieza n%]` | `:77` | parcial | `SelfTest.Hud.cs:1337` pedía `[dano:`, el nombre y `40%` por separado; ahora `:1348` pide el texto entero |
| `Acople: falta … m` | `:136` | sí | `SelfTest.Hud.cs:1125` |
| `Acople: acerca … m/s` | `:141` | sí | `SelfTest.Hud.cs:1131` |
| `Acople: gira … grados` | `:146` | sí | `SelfTest.Hud.cs:1138` |
| `Acople: en rango` | `:149` | sí | `SelfTest.Hud.cs:1121` |
| `Acople con X: masa n t.` | `:165` | sí | `SelfTest.Hud.cs:1265` |
| palabras de fase de maniobra (`:304-312`) | 5 variantes | parcial | `SelfTest.Hud.cs:1403`: distinto, no vacío, sin acentos, sin `desconocido`; sólo `en espera` es literal |
| palabras de fase de transferencia (`:319-329`) | 7 variantes | parcial | `SelfTest.Hud.cs:1404`: igual; sólo `esperando ventana` es literal |

### `Hud.cs` (franja de controles)

| renglón | sitio | afirmado | dónde |
|---|---|---|---|
| renglones 1 a 5 de la franja | `:258-267` | parcial | `HudKeys` (`:29-49`): 18 llaves con su acción, más `HudEvaBlock` (`:55`) exacto; el resto de la redacción no |
| `EVA afuera: W/S empujar …` | `:271` | sí | `HudEvaBlock`, `SelfTest.Hud.cs:270` |

## Las cinco cubiertas por el ítem 356

Ninguna de las cinco dependía de tocar `Hud*.cs`: el texto ya existía y sólo
faltaba el aserto. Cada una lee la celda del **texto medido** —el que ve el
jugador— y la contrasta con las propiedades del núcleo, no con una copia del
formateo.

| # | renglón | aserto | por qué es de las más importantes |
|---|---|---|---|
| 1 | `Modo …` (`Hud.Telemetry.cs:167`) | `modeWordsShown`, `SelfTest.Hud.cs:1449`: `Modo apoyada` y `Modo vuelo` con su `tiempo x<velocidad del control de tiempo>` | es el estado del vuelo; las palabras no estaban afirmadas |
| 2 | `Combustible … masa … delta-v` (`:152-153`) | `fuelLineOk`, `:1479`: renglón completo desde `FuelMass`, `TotalMass` y `DeltaV` de la nave de la partida rápida | es la cifra que decide si se llega |
| 3 | `Velocidad …` (`:149`) | `speedLineOk`, `:1491`: renglón completo desde `Speed`, `VerticalSpeed` y `HorizontalSpeed` del descenso real | segundo renglón, el número que se mira en cada aproximación |
| 4 | `Temperatura … / tolerancia …` (`:65-66`) | `thermalOk`, `:1537`: por debajo del 70 % sin sufijo, por encima con `SOBRECALENTANDO`, y ausente en frío; la tolerancia sale de la pieza | es el único aviso previo a quemarse |
| 5 | `   [dano: pieza n%]` (`Hud.Marks.cs:77`) | `damageExact`, `:1348`: el renglón termina exacto en `   [dano: Capsula pequena 40%]` | el daño no tenía formato afirmado, sólo tres subcadenas |

Energía y aviso de acople —las otras dos categorías del encargo— **ya tenían
texto literal** (`SelfTest.Hud.cs:446`/`:596` y `:1121-1143`/`:1265`), así que no
se duplicaron: los dos lugares libres fueron a velocidad y al aviso térmico.

## Que muerde

`text
mutación 1: Hud.Telemetry.cs:152 «masa» -> «peso»
HUDTEST texto … combustible="Combustible 54,00 t   peso 68,42 t   delta-v 3662 m/s" … combustible_ok=False … ok=False
HUDTEST FALLIDO

mutación 2: Hud.Telemetry.cs:27 «apoyada» -> «posada»
HUDTEST texto modo_apoyada="Modo posada" … modo_ok=False … ok=False
HUDTEST FALLIDO
`

Las dos revertidas; después, `HUDTEST OK`. Ninguna de las dos mutaciones movía
una sola bandera antes de esta unidad: `ModeLineNamed` acepta cualquier palabra
después de `Modo ` y el renglón de combustible no se miraba.

## Las que quedan fuera, y por qué

| renglón | motivo |
|---|---|
(borrar la fila)
`

`text
| `sin orbita` / `apoapsis … periapsis …` (`:33`, `:37-38`) | mismo motivo por `FormatDistance`; además es un par de variantes que pide dos vuelos en órbita, que la escena del HUD no arma hoy |
| `SOBRECALENTAMIENTO` / `IMPACTO A …` (`:51-52`) | necesitan `Mode == Destroyed` con `OverheatedPart` o `LastImpactSpeed`, que el simulador fija por dentro; llegar a destrucción real en la escena del HUD pide un reingreso completo |
| `Nodo en …` (`:83-85`) | depende de un `ManoeuvreNode` con quema calculada; la escena arma uno para las fases, pero fijar `quema … s` pide repetir `BurnDuration` en la prueba |
| `Destino … dv … viaje … ventana` (`:96-98`) | depende de `TransferPlanner`, que ya tiene su propia suite en el núcleo; afirmar aquí el reparto `dv + viaje + ventana` duplicaría esa medición |
| `Destino …: sin plan (motivo)` (`:117-118`) | el motivo lo escribe `TransferPlanner.NoPlanReason`; su texto pertenece a la suite del planificador |
| `Mision: …` (`:141-144`) | vuelve a `FormatDistance` y necesita `TelemetryRecorder` con historia propia; hoy la escena no lo llena |
(borrar la fila)
`

Recuento del ítem 359: el bloque de código se reemplaza entero (no por línea,
porque cambian seis renglones del recuento y las cifras de dos filas).

`text
| estados de `Ruedas:` (`sin mando`, `sin energia`, …) (`:347-355`) | los cuatro estados existen pero sólo el de apoyo tiene vuelo montado; afirmarlos pide cuatro vuelos nuevos |
| estados de `Aletas:` (`sin aire`, `neutras`, `alabeando der`) (`:385-391`) | igual: hay un solo vuelo con aleta y par positivo |
| palabras de fase distintas de `en espera` / `esperando ventana` (`Hud.Marks.cs:304-329`) | se recorren los enums y se exige que sean distintas y sin acentos, pero afirmar las diez restantes es texto de una línea condicional que hoy no se alcanza en la escena |
| redacción de la franja más allá de las 18 llaves (`Hud.cs:258-267`) | `HudKeys` afirma llave y acción; el resto de cada renglón (orden, `+/- zoom`, `Alt + clic pieza`) no está afirmado |

## Recuento

`text
sitios de formato en Hud*.cs                       41   (31 + 5 + 5)
variantes de renglón (mutuamente excluyentes)      56
con texto literal afirmado                         34   (sí, ver tablas)
con aserción parcial (forma o subcadena)            9
sin ninguna aserción de texto                      13
cubiertas por el ítem 356                           5   (Modo, Combustible,
                                                        Velocidad, Temperatura,
                                                        [dano] exacto)
líneas con prefijo HUDTEST que imprime --hud-test   32   (antes 31: la familia
                                                        nueva `texto`)
`

## Key Learnings

- La escena del HUD afirma mucho más de lo que parece, pero casi todo lo afirma
  por **celdas**: `Etapa`, `Modo`, `Ruedas` y `Aletas` comprueban la unidad y el
  orden, no las palabras de estado. La deuda real no son las líneas sin aserto
  sino los **estados** sin aserto.
- Las líneas que se quedan fuera se quedan por una razón repetida: `FormatDistance`
  y `TelemetryRecorder` son privados del HUD, y afirmar su salida obliga a copiar
  la regla de formato en la prueba.
- `ModeLineNamed` aceptaba `Modo posada` igual que `Modo apoyada`: una aserción de
  forma no muerde ante un cambio de vocabulario, y eso sólo se ve mutando.
