# Pruebas con dientes: segunda tanda de banderas de escena

Auditoría por mutación de las seis banderas del ítem 148 de `TODO.md`:
`--system-test`, `--menu-test`, `--design-test`, `--editor-test`, `--perf-test`
y `--mar-test`. Una bandera **muerde** si sale con código 1 al neutralizar la
regla que dice verificar; si sigue en `OK`, corre y no mide.

## Método

Mutación mínima → `dotnet build Ors.slnx` → **sólo** esa bandera
(`--headless --path game --quit-after 200000 -- --<bandera>`, y
`--path game res://Scenes/Editor.tscn -- --editor-test`) → se anota la línea que
la delata → se restaura y se confirma verde. La suite de `dotnet test` no se
ejecutó. Hash agregado de los 111 `.cs` de `src/` y `game/Scripts/` (sin `bin/`
ni `obj/`) =
`A8E0C39C12E74BC1F3294E4BF59B4FD2CEA7800A3503CC65F2BB3DC67528A2C7`, antes y
después; `git status --short` vacío.

## Resultado

**Cuatro de las seis muerden.** Las dos verdes imprimen el número que deberían
exigir y no lo comparan.

**Corrección del 29/11/2026: hoy muerden las seis.** Los ítems 158 y 159 de
`TODO.md` agregaron las dos aserciones que faltaban y las filas 2 y 4 quedaron
obsoletas en su veredicto. El veredicto de arriba es el del día de la auditoría y
se conserva; el detalle está en «Corrección del 29/11/2026».

| # | bandera | mutación (archivo:línea) | corrida | veredicto |
|---|---------|--------------------------|---------|-----------|
| 1 | `--system-test` | `src/Ors.Core/World/SystemMapFrame.cs:42`: `body.Parent != Focus` → `!ReferenceEquals(body, Focus)`; el encuadre cuenta sólo el radio del foco | `SYSTEMTEST foco_tierra_hijos=2 luna_px=11220 foco_sol_hijos=10 pluton_px=2135045` + `SYSTEMTEST FALLIDO`, exit 1 | **Muerde** |
| 1b | `--system-test` | *(extra)* `SystemMapFrame.cs:42` → `body.Parent == Focus`; mide todo menos los hijos y el encuadre se aleja | `SYSTEMTEST foco_tierra_hijos=2 luna_px=0 foco_sol_hijos=10 pluton_px=330` + `SYSTEMTEST OK`, exit 0 | **Siguió verde** |
| 2 | `--menu-test` | `src/Ors.Core/Parts/ExampleVessels.cs:87`: se quita `nose_cone_2x2` de la nave de servicio (13 → 12 piezas) | `MENUTEST botones=6 titulo="ORBITAL ROCKET SIMULATOR" naves=2`, `MENUTEST naves_ejemplo=servicio=12/True,carga=6/True` + `MENUTEST OK`, exit 0 | **Siguió verde** (corregido el 29/11/2026: hoy muerde, ver la corrección) |
| 2b | `--menu-test` | *(extra)* `game/Scripts/Menu.cs:98-101`: se omite el botón de "Carga pesada" | `MENUTEST botones=6 … naves=1` + `MENUTEST FALLIDO`, exit 1 | **Muerde** |
| 3 | `--design-test` | `src/Ors.Core/Persistence/VesselDesignStore.cs:74`: `design.Parts` → `design.Parts.GetRange(0, Count - 1)`; no restaura la última pieza | `DESIGNTEST nave="Demostracion" piezas=6/7 masa=64,18/68,18 etapas=2/2 valida=False` + `DESIGNTEST FALLIDO`, exit 1 | **Muerde** |
| 4 | `--editor-test` | `src/Ors.Core/Career/CareerRules.cs:164`: `if (!career.TrySpend(price))` → `if (price < 0)`; comprar una pieza del catálogo no descuenta | `EDITORTEST tienda abierta=True cerrada=True compradas=6/6 archivo=True releidas=6 saldo_inicial=10001200 gastado=2900 saldo=9998300 descontado=True … piezas=9/9 estado=True fondos=9998300` + `EDITORTEST catalogo=30 paleta=30 seleccionadas=30 faltan=ninguna repetidas=0 texto=ok` + `EDITORTEST OK`, exit 0 | **Siguió verde** (corregido el 29/11/2026: hoy muerde, ver la corrección) |
| 5 | `--perf-test` | `game/Scripts/SelfTest.World.cs:397`: `stepsDone = …` menos 1, un paso que no corrió | `PERFTEST resumen cuerpos=40 piezas=30/30 pasos=5199/5200 altura_media=1049.864 cache=64/64 acierto=True ok=False digest=6335669b` + `PERFTEST FALLIDO`, exit 1 | **Muerde** |
| 6 | `--mar-test` | `game/Scripts/WorldRenderer.cs:254-258`: `SurfaceLayerOrder` invertido (`Ground`, `Water`) | `MARTEST orden=terreno,mar esperado=mar,terreno` + `MARTEST FALLIDO`, exit 1 | **Muerde** |

## Las que no mordían (ver la corrección al final)

### 2. `--menu-test` no ancla la composición de las naves de ejemplo — corregido el 29/11/2026

Perder una punta no rompe la estructura, así que la bandera pasa con
`servicio=12/True`. Exige el conteo de botones y la validez, no la nave:

`csharp
// Menu.cs:121-122 — lo único que exige del menú
int shipButtons = examples.GetChildCount - 1;
bool examplesOk = shipButtons == ExampleShips.All.Count;

// Menu.cs:127-130 — del arma de la nave sólo mira la validez
var vessel = ship.Build;
var structure = vessel.Validate;
examplesOk &= structure.IsValid;                 // 12 piezas sigue siendo válido
shipReports.Add($"{ship.Id}={vessel.Parts.Count}/{structure.IsValid}");   // se imprime y nadie lo compara
`

**Aserción que faltaría**, la composición anclada a mano como ya hace
`--design-test` con las doce piezas de `SelfTest.World.cs:638-654`:

`csharp
// junto a examplesOk, en Menu.cs:124-131
var expected = new Dictionary<string, int> { ["servicio"] = 13, ["carga"] = 6 };
examplesOk &= vessel.Parts.Count == expected[ship.Id];
`

### 4. `--editor-test` compra el catálogo sin comprobar el descuento — corregido el 29/11/2026

La tienda de mejoras compara saldo antes y después (`Editor.cs:386-448`,
`descontado=True`), pero la compra suelta del catálogo descarta el resultado y no
vuelve a mirar el saldo. La única línea con fondos se imprime **antes** de este
bucle:

`csharp
// Editor.cs:115-118
foreach (PartDefinition part in PartCatalog.All)
{
    CareerRules.Buy(_career, part.Id);      // UnlockResult descartado
}
`

**Aserción que faltaría**, la foto de saldo y la suma de lo que la compra
descontó de verdad (`CareerRules.PriceOf` es público, `CareerRules.cs:115`):

`csharp
double fundsBeforeParts = _career.Funds;
double expectedPartsCost = 0.0;
foreach (PartDefinition part in PartCatalog.All)
{
    if (CareerRules.Buy(_career, part.Id).Success)
    {
        expectedPartsCost += CareerRules.PriceOf(part.Id);
    }
}

bool partsDeducted = expectedPartsCost > 0.0
                     && System.Math.Abs(_career.Funds - (fundsBeforeParts - expectedPartsCost)) < 1e-6;
`

Con la mutación el saldo no baja y `partsDeducted` falla; hay que sumarlo a `ok`
(`Editor.cs:164`).

### 1b. `--system-test` juzga el encuadre sólo por exceso

Las dos comprobaciones geométricas son cotas superiores:

`csharp
// SelfTest.World.cs:609-610
bool moonFits = moonPixels <= half;
bool sunFits = sunFrame.PositionOf(system.Require("Pluto")).Magnitude * sunFrame.Scale <= half;
`

Un encuadre que se aleja de más hace entrar todo: con la mutación la Luna queda
en `luna_px=0` —el sistema entero en un píxel, que no es la Tierra y su luna— y la
bandera dice `OK`. La mutación que acerca (1) sí muerde.

**Aserción que faltaría**, la cota inferior, con el valor medido hoy (`luna_px=151`
sobre `half=360`):

`csharp
bool moonVisible = moonPixels >= half * 0.25;
`

## Corrección del 29/11/2026

Los ítems 158 y 159 de `TODO.md` cerraron las dos aserciones que faltaban, así
que **las seis mutaciones numeradas (1 a 6) muerden**. Lo que el auditor
concluyó de cada fila sigue en pie y se conserva arriba: el diagnóstico era
correcto y lo que cambió es que ahora hay una comparación que lo delata.

- **Fila 2, `--menu-test`.** `Menu.cs:129-144` fija a mano la composición
  esperada de cada nave (`servicio` = 13, `carga` = 6) en vez de leerla de
  `ExampleShips`, calcula `piezas_ok` por nave y lo suma al veredicto
  (`examplesOk &= structure.IsValid && piecesOk`, `Menu.cs:142`); con
  `SelfTest.Quit(examplesOk ? 0: 1)` (`Menu.cs:150`), la misma mutación de
  `ExampleVessels.cs:87` —una pieza menos en la nave de servicio— ahora imprime
  `esperadas=13 piezas_ok=False` en esa nave y cierra con `MENUTEST FALLIDO`,
  exit 1:

  `text
  MENUTEST naves_ejemplo=servicio=12/True esperadas=13 piezas_ok=False,carga=6/True esperadas=6 piezas_ok=True
  MENUTEST FALLIDO
  `

  Para comparar, la corrida sana de hoy: `MENUTEST naves_ejemplo=servicio=13/True
  esperadas=13 piezas_ok=True,carga=6/True esperadas=6 piezas_ok=True`.

- **Fila 4, `--editor-test`.** `Editor.cs:119-138` toma el saldo antes de la
  compra suelta del catálogo, suma `CareerRules.PriceOf` de cada compra aceptada
  y compara el saldo al terminar; `partsDeducted` entra en `ok`
  (`Editor.cs:184-185`) y el veredicto nombra el motivo (`Editor.cs:193-197`).
  Con `CareerRules.Buy` mutado para no descontar, el saldo no baja y la corrida
  cierra con:

  `text
  EDITORTEST FALLIDO: saldo del catalogo: bajo 0 y debia bajar 3213
  `

  exit 1. `suma=3213` es lo que costaban las compras aceptadas en esa corrida;
  el número depende del balance del catálogo y no se congela.

Esta unidad no volvió a correr Godot. El «bajo 0 y debia bajar 3213» es literal
de la corrida de mutación del ítem 159 y los campos están transcritos de los
`GD.Print` de `Menu.cs:143-144` y `Editor.cs:137-138`; la línea roja de
`MENUTEST` está reconstruida con ese formato sobre la mutación de la fila 2 —el
ítem 158 no archivó su salida—, así que lo que muerde ahí es `piezas_ok=False` y
el `MENUTEST FALLIDO` que sale de `Menu.cs:142,150`, no una transcripción.

## Key Learnings

- Las cuatro que muerden lo hacen por una comparación contra un número del propio
  autotest (`piezas=6/7`, `digest=6335669b`, `orden=terreno,mar`, `luna_px=11220`);
  las verdes sólo comparan validez o no vuelven a mirar el saldo.
- Imprimir no es exigir: `servicio=12/True` y `luna_px=0` salen en corridas `OK`.
  Un campo de la salida sin comparación es cobertura aparente. Desde el
  29/11/2026 dos de esos campos se comparan (ver la corrección); `luna_px` sigue
  sin cota inferior.
- El digest de `--perf-test` es el único que ancla el pasado: un paso de menos
  cambia el número y tumba la corrida sin que nadie lea el campo.
