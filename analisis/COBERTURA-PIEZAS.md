# Cobertura de piezas

Auditoría del catálogo de 30 piezas
(`src/Ors.Core/Parts/PartCatalog.cs:57`) contra los cuatro caminos por los que el
jugador llega a una pieza: el editor, la carrera, el HUD y las escenas o sus
autotests.

La auditoría original fue de solo lectura: no modificó código ni pruebas, no
ejecutó Godot y no tocó el índice de git. Cada afirmación de las secciones sin
nota de vigencia lleva `archivo:línea` del árbol auditado
(`ors-piezas-cobertura`, 29/11/2026); las secciones
reauditadas el 29/11/2026 citan el árbol `ors-cobertura-hud`. Cuando un frente no
se pudo determinar se dice y se explica por qué (ver «No determinado»).

> **Nota de vigencia (29/11/2026, árbol `ors-cobertura-hud`, ítem 122).** Se
> reauditaron el frente de HUD y la cifra de aterrizajes. La sección «HUD» ya no
> es histórica: describe el `Hud.cs` de este árbol, con 29 líneas de telemetría
> (22 condicionales) más tres marcas en la línea de modo, el aviso temporal y la
> franja de controles. La carrera también cambió desde la auditoría original: el
> aterrizaje paga (`FlightIncome.cs:57-98`, `Main.cs:1218`) y una pieza atada a
> una mejora ya no se compra suelta (`CareerRules.cs:155-161`). El catálogo
> completo cuesta 6122 créditos —3222 de piezas sueltas más 2900 de mejoras— y,
> descontados los 1200 iniciales, son 25 aterrizajes de 198 (ítem 625: eran 6113,
> 26 y 196 antes de las once masas del ítem 398); la medición y su comando están
> en «Carrera». La prueba fija la cuenta entera: 198 (`CareerTests.cs:205`), 3222,
> 2900, 4922 y 25 (`CareerTests.cs:238-241`). El comentario de
> `CareerRules.MissionReward` (`CareerRules.cs:183-192`) ya dice 198, 6122 y 25
> (ítem 627).

## Resumen por frente

| Frente | Cubiertas | Parciales | No cubiertas | Total |
| --- | --- | --- | --- | --- |
| Editor (aparece en la paleta) | 30 | 0 | 0 | 30 |
| Carrera (se puede obtener) | 30 | 0 | 0 (25 aterrizajes para el catálogo) | 30 |
| HUD (reauditada, 29/11/2026) | 24 | 1 | 0 (+5 sin estado propio) | 25 con estado |
| Escena o autotest | 30 | 0 | 0 sin ninguna referencia en `game/` | 30 |

El hueco de fondo de la auditoría original —la carrera no tenía ingresos— está
cerrado: `FlightIncome.Observe` acredita el premio al aterrizar y el HUD lo
muestra como `Fondos:`. El HUD cubre las nueve mecánicas que enumera
`PartSystemsText`; solo queda parcial el puerto de atraque, con límite aceptado
(deuda 11). El frente de escenas se había cerrado con la deuda 15.

## Cómo leer la tabla

- **editor**: `sí` significa que la pieza recibe un botón en la paleta. Las 30
  comparten la misma ruta (`Editor.cs:617-619`, `:644-649`), sin filtro de
  categoría, precio ni estado de carrera; la cita de la columna se da una sola
  vez porque aplica igual a todas (ver «Editor»).
- **carrera**: `inicial` = viene desbloqueada en una carrera nueva
  (`CareerRules.cs:64-71`); `árbol:<mejora>` = figura en `UnlockedParts` de esa
  mejora (`UpgradeTree.cs:89`, `:98`, `:106`, `:120`, `:130`, `:140`) y solo se
  obtiene comprándola (`CareerRules.cs:155-161`); `compra <precio>` = se compra
  pieza por pieza con `CareerRules.Buy` al precio de `CareerRules.PriceOf`
  (`CareerRules.cs:138-173`, `:115-120`). El precio citado es
  `base de categoría + 10 × masa seca` (`CareerRules.cs:118`, `:275-288`).
- **HUD**: `✓` = el jugador lo lee en una línea del HUD, aunque la línea sea
  condicional (la condición está en la sección «HUD»); `~` = solo un aviso
  transitorio de 5 s o una lectura que no llega a describir el estado de la
  pieza; `✗` = sin ninguna lectura; `n/a` = la pieza no tiene estado propio que
  leer.
- **escena/autotest**: el uso más significativo fuera de las pruebas xUnit. Las
  tres escenas `.tscn` no contienen piezas (ver «Escenas»); `solo autotest`
  significa que la pieza no tiene uso en el camino jugable y solo se instancia en
  la nave de catálogo del autotest de rendimiento (`SelfTest.World.cs:435-453`,
  invocada en `:232`), en la del editor (`Editor.cs:140-157`) y en las pruebas
  xUnit.

## Tabla de las 30 piezas

| # | id | categoría | editor | carrera | HUD | escena/autotest | veredicto |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `capsule_small` | Command | sí | inicial | ✓ tripulación `Hud.Telemetry.cs:159` (`Main.cs:1129-1132`); térmico `Hud.Telemetry.cs:54-67` | `SampleVessel.cs:75`; `ExampleVessels.cs:70` | cubierta |
| 2 | `probe_core` | Command | sí | árbol:`upgrade_solar` | ✓ `Sonda: …` `Hud.Telemetry.cs:536-538` | `Main.cs:1454` (sonda de la tecla Y); `ExampleVessels.cs:79` | cubierta |
| 3 | `tank_1x2` | FuelTank | sí | inicial | ✓ combustible agregado `Hud.Telemetry.cs:136` | `Main.cs:1456`; `ExampleVessels.cs:68` | cubierta |
| 4 | `tank_2x4` | FuelTank | sí | compra 100 | ✓ `Hud.Telemetry.cs:136` | `SampleVessel.cs:70` | cubierta |
| 5 | `tank_2x8` | FuelTank | sí | compra 120 | ✓ `Hud.Telemetry.cs:136` | `ExampleVessels.cs:121` (Carga pesada) | cubierta |
| 6 | `tank_4x8` | FuelTank | sí | compra 160 | ✓ `Hud.Telemetry.cs:136` | `ExampleVessels.cs:120` (Carga pesada) | cubierta |
| 7 | `engine_kolibri` | Engine | sí | inicial | ✓ empuje de la etapa activa `Hud.Telemetry.cs:144-146` | `SampleVessel.cs:73`; `ExampleVessels.cs:67` | cubierta |
| 8 | `engine_hawk` | Engine | sí | compra 435 | ✓ `Hud.Telemetry.cs:144-146` | `SampleVessel.cs:69` | cubierta |
| 9 | `engine_valiant` | Engine | sí | compra 420 | ✓ `Hud.Telemetry.cs:144-146` | `ExampleVessels.cs:130` (Carga pesada) | cubierta |
| 10 | `engine_frontier` | Engine | sí | compra 460 | ✓ `Hud.Telemetry.cs:144-146` | `ExampleVessels.cs:131` (Carga pesada) | cubierta |
| 11 | `engine_titan` | Engine | sí | compra 520 | ✓ `Hud.Telemetry.cs:144-146` | `ExampleVessels.cs:119` (Carga pesada) | cubierta |
| 12 | `rcs_thruster` | Rcs | sí | árbol:`upgrade_rcs` | ✓ `RCS: …` `Hud.Telemetry.cs:546-577` | `ExampleVessels.cs:77`; `SelfTest.Hud.cs:547` | cubierta |
| 13 | `booster_solid_1x2` | Engine | sí | compra 420 | ✓ `Booster solido …` `Hud.Telemetry.cs:202-232` | `SelfTest.Flight.cs:523` | cubierta |
| 14 | `strut_1x1` | Structural | sí | compra 41 | n/a sin estado | `Editor.cs:367` | cubierta |
| 15 | `strut_1x4` | Structural | sí | árbol:`upgrade_staging` | n/a sin estado | `ExampleVessels.cs:83` | cubierta |
| 16 | `gravity_ring_4x2` | Structural | sí | compra 52 | ✓ `Anillo: …` `Hud.Telemetry.cs:592-600` | `ExampleVessels.cs:74`; `SelfTest.Hud.cs:548` | cubierta |
| 17 | `fuel_pipe_1x1` | Structural | sí | compra 41 | n/a sin estado (límite aceptado, deuda 16) | `SelfTest.Flight.cs:527` | cubierta |
| 18 | `wheel_1x1` | Structural | sí | compra 45 | ✓ `Ruedas: …` `Hud.Telemetry.cs:313-329` | `SelfTest.Flight.cs:526` | cubierta |
| 19 | `escape_tower_1x2` | Structural | sí | compra 55 | ✓ `Torre: …` `Hud.Telemetry.cs:451-472` | `SelfTest.Flight.cs:520`; `SelfTest.Hud.cs:1009` | cubierta |
| 20 | `decoupler_2x1` | Separator | sí | árbol:`upgrade_staging` | ✓ línea de etapa `Hud.Telemetry.cs:144` | `SampleVessel.cs:72` | cubierta |
| 21 | `fairing_2x2` | Aerodynamic | sí | compra 122 | ✓ `Carenado: …` `Hud.Telemetry.cs:474-513` | `ExampleVessels.cs:84`; `SelfTest.Hud.cs:1015` | cubierta |
| 22 | `nose_cone_2x2` | Aerodynamic | sí | árbol:`upgrade_staging` | n/a sin estado | `ExampleVessels.cs:87` | cubierta |
| 23 | `fin_small` | Aerodynamic | sí | inicial | ✓ `Aletas: …` `Hud.Telemetry.cs:350-362` | `SelfTest.Flight.cs:529` | cubierta |
| 24 | `parachute_2x1` | Utility | sí | inicial | ✓ `Paracaidas: …` `Hud.Telemetry.cs:392-420` | `SelfTest.Hud.cs:743` | cubierta |
| 25 | `balloon_2x2` | Utility | sí | compra 104 | ✓ `Globo: …` `Hud.Telemetry.cs:253-265` | `SelfTest.Flight.cs:530` | cubierta |
| 26 | `heat_shield_2x1` | Utility | sí | árbol:`upgrade_thermal` | ✓ tolerancia mínima en la línea térmica `Hud.Telemetry.cs:59-66` | `ExampleVessels.cs:69` | cubierta |
| 27 | `landing_leg` | Utility | sí | árbol:`upgrade_landing` | n/a: su efecto es la tolerancia al impacto, sin estado que leer (`PrecisionLandingRules.cs:34-41`) | `ExampleVessels.cs:73`; `PrecisionLandingTests.cs:138` | cubierta |
| 28 | `battery_1x1` | Utility | sí | árbol:`upgrade_solar` | ✓ `Energia: …` `Hud.Telemetry.cs:275-279` | `ExampleVessels.cs:78`; `SelfTest.Hud.cs:510` | cubierta |
| 29 | `base_core_2x2` | Utility | sí | compra 118 | ✓ marca `[anclada]` `Hud.Marks.cs:33-34`, `Hud.Telemetry.cs:151` | `SelfTest.Base.cs:62` | cubierta |
| 30 | `docking_port_1x1` | Docking | sí | árbol:`upgrade_docking` | ~ `Acople: …` `Hud.Marks.cs:127-150`, `:176-211`; aviso de 5 s `:164-165`, sin estado persistente (deuda 11, límite aceptado) | `Main.cs:1224` (sonda de la tecla Y); `ExampleVessels.cs:80` | HUD parcial |

Conteo: 29 cubiertas, 0 solo en autotests, 0 con el HUD ausente y 1 con el HUD
parcial (el puerto de atraque, límite aceptado en la deuda 11). Ninguna queda sin
mecánica.

## Editor

Las 30 aparecen. `BuildPalette` recorre **todas** las categorías del enum y
**todo** el catálogo: `Editor.cs:617` (`System.Enum.GetValues<PartCategory>`),
`:619` (`PartCatalog.ByCategory(category)`), `:644-649` (un `PartButton` por
pieza, agregado a `_paletteButtons`). No hay ningún filtro por precio, por
desbloqueo ni por pieza oculta: el estado de carrera no se consulta en
`BuildPalette` (`Editor.cs:602-655`). El precio solo aparece después, en la línea
de estado (`Editor.cs:1008-1019`), y una pieza bloqueada se compra al pulsarla
(`Editor.cs:950-962`).

Dos verificaciones dentro del autotest del editor fijan lo mismo que se midió
aquí: compra las mejoras y después el catálogo con `CareerRules.Buy`
(`Editor.cs:113-131`) y exige que el número de botones sea igual al del catálogo
y que no falte ninguno (`Editor.cs:315-320`).

- **No alcanzables: ninguna.**

## Carrera

Formalmente, las 30 se pueden obtener. La distribución es:

- **5 iniciales**: `capsule_small`, `tank_1x2`, `engine_kolibri`,
  `parachute_2x1`, `fin_small` (`CareerRules.cs:64-71`).
- **9 en el árbol**: `rcs_thruster` (`UpgradeTree.cs:89`), `heat_shield_2x1`
  (`:98`), `decoupler_2x1`, `strut_1x4` y `nose_cone_2x2` (`:106`),
  `docking_port_1x1` (`:120`), `landing_leg` (`:130`), `battery_1x1` y
  `probe_core` (`:140`). Estas nueve **no se compran sueltas**:
  `CareerRules.Buy` consulta `UpgradeTree.UpgradeForPart` y rechaza la compra
  (`CareerRules.cs:155-161`, `UpgradeTree.cs:35-44`).
- **16 por compra directa** con `CareerRules.Buy` (`CareerRules.cs:138-173`). El
  `switch` de precio base cubre las nueve categorías (`CareerRules.cs:275-288`),
  así que ninguna pieza queda sin precio.

### El catálogo completo cuesta 25 aterrizajes (medido el 01/12/2026, ítem 625)

Con la compuerta de mejoras, el catálogo completo no se mide sumando los precios
de las 25 piezas no iniciales: las 9 que entrega el árbol no se compran sueltas y
hay que pagar su mejora. La medición sobre `PartCatalog` y `UpgradeTree` de este
árbol da **3222 créditos de piezas sueltas + 2900 de mejoras = 6122**; menos los
1200 de `StartingFunds` (`CareerRules.cs:54`) quedan **4922**, que a 198 por
aterrizaje (`CareerRules.cs:200-218`) son **25 aterrizajes**
(`ceil(4922 / 198) = 25`; 24 aterrizajes dan 4752 y faltan 170).

Comando con el que se midió (lee los dos catálogos y aplica el precio de
`CareerRules.PriceOf`: base de categoría + 10 × masa seca, redondeo alejado de
cero):

`powershell
$cat = Get-Content -Raw 'src/Ors.Core/Parts/PartCatalog.cs'
$base = @{ Command=500; FuelTank=80; Engine=400; Structural=40; Aerodynamic=120;
           Utility=100; Separator=250; Docking=300; Rcs=150 }
$parts = foreach ($m in [regex]::Matches($cat, 'new\(\)\s*\{(?<b>[^}]*)\}')) {
  $b = $m.Groups['b'].Value
  if ($b -match 'Id\s*=\s*"(?<id>[^"]+)"') {
    $c  = [regex]::Match($b, 'Category\s*=\s*PartCategory\.(?<c>\w+)').Groups['c'].Value
    $dm = [double][regex]::Match($b, 'DryMass\s*=\s*([0-9.]+)').Groups[1].Value
    [pscustomobject]@{ Id=$Matches['id']; Category=$c; DryMass=$dm
      Price=[int][math]::Round($base[$c] + 10*$dm, 0, [MidpointRounding]::AwayFromZero) }
  }
}
$tree = Get-Content -Raw 'src/Ors.Core/Career/UpgradeTree.cs'
$costs = @([regex]::Matches($tree, 'Cost\s*=\s*(?<n>\d+)') | % { [int]$_.Groups['n'].Value })
$gated = @([regex]::Matches($tree, 'UnlockedParts\s*=\s*new\[\]\s*\{(?<l>[^}]*)\}') |
  % { [regex]::Matches($_.Groups['l'].Value, '"(?<id>[^"]+)"') } |
  % { $_.Groups['id'].Value })
$cr = Get-Content -Raw 'src/Ors.Core/Career/CareerRules.cs'
$starters = @([regex]::Matches([regex]::Match($cr, 'StarterParts\s*=\s*\{(?<l>[^}]*)\}').Groups['l'].Value,
  '"(?<id>[^"]+)"') | % { $_.Groups['id'].Value })
$loose = $parts | ? { $starters -notcontains $_.Id -and $gated -notcontains $_.Id }
$reward = [math]::Round(($parts | ? { $starters -notcontains $_.Id } |
  Measure-Object Price -Average).Average, 0, [MidpointRounding]::AwayFromZero)
$looseSum = ($loose | Measure-Object Price -Sum).Sum
$total = $looseSum + ($costs | Measure-Object -Sum).Sum
"sueltas=$looseSum mejoras=$(($costs | Measure-Object -Sum).Sum) total=$total " +
  "premio=$reward aterrizajes=$([math]::Ceiling(($total - 1200) / $reward))"
`

Salida observada:

`text
sueltas=3222 mejoras=2900 total=6122 premio=198 aterrizajes=25
`

La cifra anterior —19— sumaba solo precios de pieza: 4951 era la suma de las 25
no iniciales compradas sueltas, entre ellas las 9 del árbol (1729 créditos a
precio suelto, medido el 01/12/2026). Con la compuerta esa suma ya no representa
el catálogo, y su reemplazo son las 6 mejoras por 2900. El comentario de
`CareerRules.MissionReward` (`CareerRules.cs:183-192`) ya dice 198, 6122 y 25
(ítem 627), y la prueba fija los mismos números (`CareerTests.cs:205`, `:238-241`).

### El árbol de mejoras sí es una compuerta

`CareerRules.Buy` (`CareerRules.cs:138-173`) consulta `UpgradeTree.UpgradeForPart`
y devuelve un rechazo con el nombre de la mejora cuando la pieza viaja dentro de
una (`CareerRules.cs:155-161`). Las nueve piezas de `UnlockedParts` se obtienen
comprando la mejora, y `Editor.cs:950-962` muestra ese rechazo en la paleta en
lugar de ofrecer la compra suelta. La frase de `NewPartsCareerTests.cs:22-27`
—«no es una compuerta universal; sólo bloquea las nueve piezas»— ahora describe
el código con exactitud.

Cinco de las seis mejoras cuestan más que la suma de las piezas que desbloquean:
`upgrade_rcs` 250 vs 151; `upgrade_thermal` 320 vs 104; `upgrade_docking` 700 vs
301; `upgrade_landing` 600 vs 101; `upgrade_solar` 650 vs 603
(`UpgradeTree.cs:88-89`, `:97-98`, `:118-120`, `:128-130`, `:138-140`). La única
que sale más barata que sus piezas es `upgrade_staging`: 380 por 252+42+121 = 415
(`:105-106`). Con la compuerta, esa comparación ya no mide una alternativa: mide
el precio obligatorio de la capacidad, no una vía que el jugador pueda esquivar.

### Los ingresos existen: el aterrizaje paga

`FlightIncome.Observe` acredita `CareerRules.MissionReward` cuando la nave
vuelve a posarse después de un despegue real de al menos 1000 m
(`FlightIncome.cs:57-98`, `:30`), y `Main.cs:1218-1226` lo llama en cada
fotograma, guarda la carrera y avisa por el HUD. El vuelo muestra los fondos en
la línea `Fondos:` (`Hud.Telemetry.cs:171-172`, `Main.cs:444`). Con 25 aterrizajes se
compra el catálogo completo: **0 piezas inalcanzables por reglas y 0 por
presupuesto**.

## HUD

El HUD es el **único** canal de estado por pieza: el renderizador pinta cada
pieza con el color de su categoría y nada más (`WorldRenderer.cs:395`, `:485`,
`:490`; `PartColors.cs:12-24`), así que ni el paracaídas desplegado ni el motor
encendido ni el daño se ven en la vista de vuelo.

`Hud.PartSystemsText` declara su alcance: «carga electrica, booster solido,
globo, ruedas, aletas, paracaidas, sonda, RCS y anillo de gravedad»
(`Hud.Telemetry.cs:174-191`). Esas nueve mecánicas de pieza tienen línea propia; la
torre y el carenado también (`Hud.Telemetry.cs:451-472`, `:474-513`), y el
atraque se trata aparte (ver «lectura parcial»).

### Líneas de telemetría (29; 7 fijas y 22 condicionales, más tres marcas)

| # | Línea | `archivo:línea` | Condición |
| --- | --- | --- | --- |
| 1 | Altura | `Hud.Telemetry.cs:132` | siempre |
| 2 | Velocidad, vertical y horizontal | `Hud.Telemetry.cs:133` | siempre |
| 3 | Descenso (actual, terminal y estado) | `Hud.Marks.cs:213-269`, emitida en `Hud.Telemetry.cs:134` | modo distinto de apoyada, amerizada o destruida; aire por encima de `ParachuteRules.MinDensity`; terminal finita y positiva (`:227-236`, `:248`) |
| 4 | Órbita (apoapsis y periapsis) | `Hud.Telemetry.cs:33-39`, emitida en `:135` | siempre; dice «sin orbita» si no hay órbita |
| 5 | Combustible, masa y delta-v | `Hud.Telemetry.cs:136-137` | siempre |
| 6 | Etapa, empuje máximo y empuje/peso | `Hud.Telemetry.cs:144-146` | siempre |
| 7 | Modo y escala de tiempo | `Hud.Telemetry.cs:23-31`, emitida en `:151` | siempre |
| 7a | Marca `[piloto automatico]` | `Hud.Marks.cs:22-23`, aplicada en `Hud.Telemetry.cs:151` | `Guidance` no nulo y `OrbitReached` falso |
| 7b | Marca `[anclada]` | `Hud.Marks.cs:33-34`, aplicada en `Hud.Telemetry.cs:151` | `Vessel.IsAnchored` verdadero (`Vessel.cs:70`) |
| 7c | Marca `[dano: pieza N%]` | `Hud.Marks.cs:48`, `:63-78`, aplicada en `Hud.Telemetry.cs:151` | alguna pieza unida con `Integrity` menor que 0.9; gana la más dañada y el Id desempata |
| 8 | Temperatura y tolerancia | `Hud.Telemetry.cs:54-67` | `Sim.PeakTemperature > 1`; agrega `SOBRECALENTANDO` por encima del 70 % de la tolerancia mínima |
| 9 | Booster sólido | `Hud.Telemetry.cs:198-233` | alguna pieza unida con `SolidFuel` |
| 10 | Globo | `Hud.Telemetry.cs:235-265` | algún globo unido; «sustentando» exige aire suficiente |
| 11 | Energía (carga, capacidad y generación) | `Hud.Telemetry.cs:275-279` | `Vessel.PowerCapacity > 0`, sin depender de las ruedas |
| 12 | Ruedas (tracción y estado) | `Hud.Telemetry.cs:281-329` | al menos una rueda unida |
| 13 | Aletas (par y estado) | `Hud.Telemetry.cs:331-362` | alguna superficie de control unida |
| 14 | Paracaídas | `Hud.Telemetry.cs:364-420` | algún paracaídas unido; plegado (`:392-402`) o desplegado (`:404-419`) |
| 15 | Sonda | `Hud.Telemetry.cs:516-539` | algún núcleo de sonda unido (`IsProbeCore`, `Hud.Telemetry.cs:619-622`) |
| 16 | RCS | `Hud.Telemetry.cs:541-577` | alguna pieza de categoría `Rcs` unida |
| 17 | Anillo de gravedad | `Hud.Telemetry.cs:579-600` | zona `SpinGravityRing` en la nave (`ActivationZone.cs:263-269`) |
| 18 | EVA | `Hud.Telemetry.cs:602-609` | un tripulante afuera (`CrewRoster.Of(Vessel).Outside`) |
| 19 | Acople | `Hud.Marks.cs:127-150`, `:176-211` | flota no vacía, otra nave en el mismo cuerpo y no destruida, ambas con puerto y distancia ≤ 50 m (`DockingNoticeRange`, `Hud.Marks.cs:113`) |
| 20 | Nodo de maniobra | `Hud.Telemetry.cs:75-86` | `Node` no nulo |
| 21 | Destino y transferencia | `Hud.Telemetry.cs:88-103` | `Transfer` y `Target`, o solo `Target` («sin plan») |
| 22 | Misión (máximos y combustible) | `Hud.Telemetry.cs:121-129` | `Telemetry` no nulo y más de una muestra |
| 23 | Piloto de maniobra | `Hud.Telemetry.cs:105-112` | `Burn` no nulo |
| 24 | Transferencia automática | `Hud.Telemetry.cs:114-119` | `TransferPilot` no nulo |
| 25 | Tripulación | `Hud.Telemetry.cs:159`; `Main.cs:1129-1132` | `CrewText` no vacío, que `Main` llena con `roster.Count > 0` |
| 26 | Desafío | `Hud.Telemetry.cs:160`; `Main.cs:50`, `:443`, `:1156-1168` | siempre: `Main` crea un desafío al arrancar y lo actualiza en cada fotograma |
| 27 | Fondos | `Hud.Telemetry.cs:161`, `:171-172`; `Main.cs:444` | `CareerText` no vacío, que ocurre cuando hay carrera cargada (`FundsLine` devuelve vacío con `funds` nulo) |
| 28 | Tutorial | `Hud.Telemetry.cs:162`; `Main.cs:1192-1195` | `TutorialText` no vacío (paso pendiente) |
| 29 | Destrucción y su causa | `Hud.Telemetry.cs:47-52`, emitida en `:163` | modo destruida; sobrecalentamiento si hay pieza recalentada, impacto con la velocidad si no |

Fuera de la telemetría hay tres grupos: el aviso temporal (`Hud.cs:97-102`, se
borra a los 5 s en `Hud.cs:248-256`), la franja de controles (`Hud.cs:219-229`, siempre)
y su línea extra de EVA (`Hud.cs:231-234`, con un tripulante afuera).

### Piezas sin estado propio (5)

`strut_1x1`, `strut_1x4`, `fuel_pipe_1x1`, `nose_cone_2x2` y `landing_leg` no
tienen estado propio que leer. La pata sí tiene mecánica: la mejora escala la
tolerancia de impacto de las patas (`PrecisionLandingRules.cs:34-41`,
`FlightSimulator.cs:256`), pero el efecto es pasivo y no se lee en vuelo. La
tubería tampoco tiene cifra que publicar: su único efecto es el orden del
drenaje (deuda 16, límite aceptado).

### Piezas con lectura parcial (1)

- `docking_port_1x1`. La línea `Acople:` da las tres condiciones en vivo, pero
  solo con otra nave a menos de 50 m; el acople consumado fusiona las naves,
  saca a la otra de la flota (`Main.cs:1524-1540`) y deja solo un aviso de 5 s
  (`Hud.cs:249-255`), así que la línea desaparece justo cuando el puerto queda
  acoplado. **No existe** un rastro que leer: `TryMerge` agrega las piezas de la
  visitante como instancias nuevas y unidas (`VesselMerge.cs:62-71`,
  `Vessel.cs:394-398`) y no escribe ninguna bandera, el `out reason` sale vacío
  al acertar (`VesselMerge.cs:78`) y la nave se quita de la flota
  (`VesselFleet.cs:80-91`). Límite aceptado, con motivo y cifras en la deuda 11.

### Hueco transversal: la integridad ya se lee

`PartInstance.Integrity` (`PartInstance.cs:115`) se publica en la marca
`[dano: …]` (`Hud.Marks.cs:63-78`), con umbral de presentación 0.9 (`Hud.Marks.cs:48`).
La base sigue usando la integridad para elegir entre reparar y reabastecer y el
guardado la persiste; lo único que queda es que el renderizador no la dibuja
(`WorldRenderer.cs:395`).

## Escenas

Las tres escenas son un nodo único con un script: `Menu.tscn:3-5`,
`Main.tscn:3-5`, `Editor.tscn:3-5`. **Ninguna escena declara piezas**, y en
`game/` los únicos archivos que no son `.cs` son `Ors.Game.csproj`,
`project.godot` y los tres `.tscn`: no hay `.tres` ni ningún otro recurso de
datos. Toda pieza entra por código.

Hay que separar tres grupos, porque «usada en `game/`» no es lo mismo que
«jugable»:

- **21 en el camino jugable**: los 8 que ya estaban —`capsule_small`,
  `engine_hawk`, `tank_2x4`, `engine_kolibri` y `decoupler_2x1` en
  `SampleVessel.cs:69-75`, más `probe_core`, `docking_port_1x1` y `tank_1x2` en la
  sonda que suelta la tecla Y (`Main.cs:1453-1456`)— y 13 que agregan las dos
  naves de ejemplo del menú (`ExampleVessels.cs`): la «Nave de servicio» monta
  `heat_shield_2x1` (`:69`), `landing_leg` (`:73`), `gravity_ring_4x2` (`:74`),
  `rcs_thruster` (`:77`), `battery_1x1` (`:78`), `strut_1x4` (`:83`),
  `fairing_2x2` (`:84`) y `nose_cone_2x2` (`:87`); la «Carga pesada» monta
  `tank_2x8` (`:121`), `tank_4x8` (`:120`), `engine_valiant` (`:130`),
  `engine_frontier` (`:131`) y `engine_titan` (`:119`) (y repite `capsule_small`
  en `:122`).
- **9 solo en autotests del juego**: `booster_solid_1x2`
  (`SelfTest.Flight.cs:523`), `strut_1x1` (`Editor.cs:367`), `fuel_pipe_1x1`
  (`SelfTest.Flight.cs:527`), `wheel_1x1` (`SelfTest.Flight.cs:526`), `escape_tower_1x2`
  (`SelfTest.Flight.cs:520`), `fin_small` (`SelfTest.Flight.cs:529`), `parachute_2x1`
  (`SelfTest.Hud.cs:743`), `balloon_2x2` (`SelfTest.Flight.cs:530`) y `base_core_2x2`
  (`SelfTest.Base.cs:62`).
- **0 sin ninguna referencia en `game/`**: las doce piezas de la deuda 15 ya se
  montan en las naves de ejemplo. Antes de esa tanda, dos de ellas
  —`rcs_thruster` y `gravity_ring_4x2`— ya tenían una referencia en el autotest
  del HUD (`SelfTest.Hud.cs:547-548`), así que el hueco real de «sin referencia»
  era de 10, no de 12; el de «sin nave de ejemplo» sí era de 12.
- **Ninguna pieza queda fuera de todo autotest**: las 30 se instancian en la nave
  de catálogo del perfil de rendimiento (`SelfTest.World.cs:435-453`, invocada en
  `:232`); el autotest del editor, además, arma y guarda una nave propia con el
  mismo camino que los clics (`Editor.cs:140-157`). Es un dato, no cobertura de
  comportamiento: esa nave solo se usa para medir costo por paso y para probar
  guardado/relectura, no para ejercitar la mecánica de cada pieza.

Esto no es un defecto por sí mismo: el jugador arma sus naves y puede usar
cualquier pieza que compre. El dato, ya corregido, es que **9 de las 30** no
aparecen en una nave que el juego arme en su camino jugable; ninguna queda sin
referencia en `game/`.

## Deuda concreta

Cada línea es un hueco accionable o una deuda ya cerrada con su evidencia.
Estado al 29/11/2026 (ítem 245): **14 corregidas, 1 parcial, 1 límite aceptado y
ninguna abierta**. Corregidas: 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 12, 13, 14 y 15.
Parcial: 11, declarada límite aceptado en su fila y en el ítem 246 de `TODO.md`.
(`TODO.md:379`, cerrado: la decisión fue el límite aceptado). Límite aceptado: 16
(ítem 167, con el motivo escrito en su fila). Las deudas 2, 4 y 14 se marcan en
esta pasada; la 12 ya estaba corregida en su fila y la nota anterior todavía la
contaba como abierta.

Recuento medido con la marca de cada fila:

`powershell
Select-String -Path 'analisis/COBERTURA-PIEZAS.md' `
  -Pattern '^\d+\. \*\*(?<m>CORREGIDA|PARCIAL|LÍMITE ACEPTADO)' |
  Group-Object { $_.Matches[0].Groups['m'].Value } |
  Sort-Object Name | ForEach-Object { "$($_.Name)=$($_.Count)" }
`

Salida observada el 29/11/2026:

`text
CORREGIDA=14
LÍMITE ACEPTADO=1
PARCIAL=1
`

1. **CORREGIDA — Carrera con ingresos.** `FlightIncome.Observe`
   (`FlightIncome.cs:57-98`) acredita `CareerRules.MissionReward` cuando la nave
   se posa después de un despegue de al menos 1000 m (`:30`), y `Main.cs:1218-1226`
   lo llama, guarda la carrera y avisa por el HUD. El autotest del editor sigue
   regalándose créditos (`Editor.cs:107`), pero ya no es la única fuente. No se
   ejecutó el autotest en esta revisión.
2. **REABIERTA Y RECERRADA (01/12/2026, ítem 625) — Techo de 1200 contra
   6122: 25 aterrizajes.** Las once masas del ítem 398 movieron los precios y
   con ellos el premio: el catálogo completo —3222 de piezas sueltas más 2900
   de mejoras— se compra en 25 aterrizajes de 198 (medición en «Carrera»). La
   prueba `PremioDeMision_CubreElCatalogoRestanteEnVuelosFinitos`
   (`tests/Ors.Core.Tests/CareerTests.cs:222`) fija 3_222 + 2_900 − 1_200 en 25
   vuelos (`:238-241`) y `PremioDeMision_EsElPromedioDeLasPiezasQueLaCarreraNoTrae`
   (`:194`) fija el premio en 198 (`:205`). El comentario de
   `CareerRules.MissionReward` (`CareerRules.cs:183-192`) ya dice 198,
   6 122 y 25 (ítem 627).

   Texto viejo: «Queda pendiente corregir el comentario de
   `CareerRules.MissionReward` (`CareerRules.cs:181-184`) y `CareerTests.cs:203`,
   que todavía fijan 19 (ítem 120)».
3. **CORREGIDA — Regla del árbol.** `CareerRules.Buy` consulta
   `UpgradeTree.UpgradeForPart` y rechaza las nueve piezas que viajan en una
   mejora (`CareerRules.cs:155-161`, `UpgradeTree.cs:35-44`); `Editor.cs:950-962`
   muestra el rechazo. La frase de `NewPartsCareerTests.cs:22-27` («sólo bloquea
   las nueve piezas») ya describe el código.
4. **CORREGIDA (29/11/2026, ítem 245) — Precio de las mejoras vs sus piezas:
   no era una trampa.** Cerrada por análisis, sin cambio de código. Cinco de seis
   mejoras cuestan más que lo que desbloquean —250 contra 151, 320 contra 104,
   700 contra 301, 600 contra 101 y 650 contra 603— (`UpgradeTree.cs:88-89`,
   `:97-98`, `:118-120`, `:128-130`, `:138-140`), pero `CareerRules.Buy` rechaza
   la compra suelta de esas nueve piezas con el nombre de la mejora
   (`src/Ors.Core/Career/CareerRules.cs:155-161`), así que la cifra es el precio
   obligatorio de la capacidad y no una alternativa que el jugador pueda esquivar
   comprando la pieza suelta. No hace falta recalibrar el `Cost` para cerrar la
   cobertura; si se recalibra, es una decisión de balance.

   Texto viejo: «Precio de las mejoras vs sus piezas: ya no es una trampa».
5. **CORREGIDA — Energía sin ruedas.** La línea `Energia:` es propia y depende
   de `Vessel.PowerCapacity`, no de las ruedas (`Hud.Telemetry.cs:275-279`). Prueba:
   `SelfTest.Hud.cs:505-538`, con una nave de batería sin ruedas.
6. **CORREGIDA — `probe_core` con línea.** `Sonda:` publica masa y generación
   (`Hud.Telemetry.cs:536-538`), leídas de la definición. Prueba:
   `SelfTest.Hud.cs:540-637` (sonda, RCS y anillo en una nave sin ruedas).
7. **CORREGIDA — `rcs_thruster` con línea.** `RCS:` publica cantidad, empuje,
   autoridad y combustible de la etapa (`Hud.Telemetry.cs:541-577`). Prueba:
   `SelfTest.Hud.cs:578-588`.
8. **CORREGIDA — `gravity_ring_4x2` con línea.** `Anillo:` publica giro y
   gravedad en el borde con `ArtificialGravity` (`Hud.Telemetry.cs:579-600`). Prueba:
   `SelfTest.Hud.cs:548-607`, con el anillo girado por su zona real.
9. **CORREGIDA — Daño legible.** La marca `[dano: pieza N%]` sale de
   `PartInstance.Integrity` (`Hud.Marks.cs:48`, `:63-78`). Prueba:
   `SelfTest.Hud.cs:1214-1249`, con una pieza dañada. El renderizador sigue pintando
   por categoría (`WorldRenderer.cs:395`): la lectura existe, el color no.
10. **CORREGIDA — Paracaídas con línea; la persistencia ya existía.** El título
    anterior —«Paracaídas sin estado persistente»— era **falso**: el estado
    desplegado viaja al archivo en todas las piezas (`PartInstance.cs:102` →
    `SaveGame.cs:58`, `:381`) y se restaura al cargar (`SaveGame.cs:492`); la
    flota, la fusión y la copia de nave usan el mismo camino. Lo que faltaba era
    la lectura, y ahora `Paracaidas:` publica plegado o desplegado, el área y la
    fase (`Hud.Telemetry.cs:364-420`). Prueba: `SelfTest.Hud.cs:729-827`, con plegado y
    desplegado; la ida y vuelta sigue fijada por
    `UnParacaidasDesplegado_SeGuardaDesplegadoYVuelveDesplegado`
    (`tests/Ors.Core.Tests/PartStateSaveTests.cs`).
11. **PARCIAL — Atraque: límite aceptado.** La línea `Acople:` publica en vivo
    cuál de las tres condiciones falla y cuánto falta (`Hud.Marks.cs:127-150`,
    `:176-211`), pero solo con otra nave a menos de 50 m; el acople consumado
    fusiona las naves y saca a la otra de la flota (`Main.cs:1524-1540`). Se
    buscó un rastro en el anfitrión y **no hay ninguno**: `TryMerge` agrega las
    piezas de la visitante como instancias nuevas con `Attached` en verdadero y
    un identificador nuevo (`VesselMerge.cs:62-71`, `Vessel.cs:394-398`), no
    escribe ninguna bandera, el `out reason` sale vacío al acertar
    (`VesselMerge.cs:78`) y la nave se quita de la flota (`VesselFleet.cs:80-91`);
    el guardado no serializa nada del acople. Una marca derivada de la geometría
    tampoco vale: `Place` solo redondea la celda (`VesselMerge.cs:155-161`), así
    que los puertos quedan pegados con acercamientos de menos de 1,5 m por eje y
    con una celda libre en medio entre 1,5 y 2 m, tramo que
    `DockingRules.MaxDistance` permite (`DockingRules.cs:48`). **Límite aceptado**
    con cifras: pasados los 5 s del aviso (`Hud.cs:249-255`) se pierden las 3
    piezas de la sonda (`probe_core`, `docking_port_1x1`, `tank_1x2`), los 2
    puertos de la nave fusionada quedan indistinguibles —`DockingRules.Ports`
    los cuenta igual (`DockingRules.cs:132-139`)— y se pierde el único marco en
    que la línea decía «en rango». No hay un segundo instante que marcar: el
    núcleo no separa puertos, el acople no se deshace.
12. **CORREGIDA - torre y carenado con línea propia.** El HUD publica `Torre:...` (`Hud.Telemetry.cs:422-472`) y `Carenado:...` (`Hud.Telemetry.cs:474-513`), con estado real leído del núcleo y prueba de escena en `SelfTest.Hud.cs:1009`, `:1015`. Fue el ítem 117 de `TODO.md`, cerrado el 29/11/2026.
13. **CORREGIDA — `landing_leg` con mecánica.** La mejora comprada escala la
    tolerancia de impacto de las patas con `PrecisionLandingRules.ToleranceMultiplier`
    (`PrecisionLandingRules.cs:34-41`), el simulador la aplica en
    `LandingToleranceMultiplier` (`FlightSimulator.cs:256`, `:946`, `:1084`) y
    `Main.cs:243` la carga con `Main.cs:269`. Pruebas:
    `PrecisionLandingTests.cs:96-199`, incluida la que compara la integridad de
    la pata con y sin la mejora. Sigue sin línea de HUD porque su efecto es
    pasivo; figura como `n/a`.
14. **CORREGIDA (29/11/2026, ítem 245) — Línea del booster con prueba.** La
    línea (`Hud.Telemetry.cs:198-233`) ya tiene medición `HUDTEST` propia en
    `RunHudTest`: el caso de `game/Scripts/SelfTest.Hud.cs:639-727` mide los tres
    estados contra el núcleo —«sin encender» (`:662-670`), «encendido, no se
    apaga» (`:672-682`) y «encendido, agotado», este último agotando la carga con
    un paso real de física (`:684-699`)—, exige que los tres textos difieran
    (`:704-708`), que la línea falte al desprender la pieza (`:710-713`) y que
    todas las variantes entren en el ancho del viewport (`:715-718`). Emite
    `HUDTEST booster frio=… encendido=… agotado=…` (`:722-727`) y el veredicto
    `solidOk` entra en el `ok` final de `RunHudTest` (`:1453`, salida `:1462`,
    código de retorno `:1467`). El comentario del propio caso declara que cierra
    la deuda 14 (`:206-209`), y el ítem 127 de `TODO.md` está cerrado
    (`- [x] 127`, `TODO.md:263`). Lo que se verificó es el código, no una
    ejecución: en esta revisión no se corrió Godot.

    Texto viejo: «Línea del booster sin prueba. La línea existe
    (`Hud.Telemetry.cs:202-232`) pero no hay una medición `HUDTEST` de ella en
    `SelfTest.cs`. Falta un caso de booster en `RunHudTest`, como los de rueda y
    globo. Es el único hueco de prueba del frente de sistemas».
15. **CORREGIDA — 12 piezas sin nave de ejemplo.** `DemoRocket`
    (`SampleVessel.cs:69-75`) y la sonda de `Main.cs:1453-1456` no usaban
    `tank_2x8`, `tank_4x8`, `engine_valiant`, `engine_frontier`, `engine_titan`,
    `rcs_thruster`, `strut_1x4`, `gravity_ring_4x2`, `fairing_2x2`,
    `nose_cone_2x2`, `heat_shield_2x1` ni `landing_leg`. Se agregaron dos naves
    de ejemplo en `src/Ors.Core/Parts/ExampleVessels.cs` (los constructores y el
    record; el listado sigue en `game/Scripts/ExampleShips.cs:19-23`), lanzables
    desde el menú y armadas por su fachada (`ExampleShips.cs:21-22`) y por la
    suite (`LineasDelHudEnNavesDeFabricaTests.cs:171`, `:189`):
    «Nave de servicio» (13 piezas: Kolibri, tanque 1×2, escudo térmico, cápsula,
    pata, anillo, RCS, batería, sonda, puerto, estructura 1×4, carenado y cono) y
    «Carga pesada» (6 piezas: Titan, tanque 4×8, tanque 2×8, cápsula, Valiant y
    Frontier). `--design-test` guarda y relee las tres naves y fija que las doce
    piezas estén montadas (`DESIGNTEST ejemplo_piezas=12/12`); `--menu-test`
    arma las dos desde el menú y exige estructura válida. Evidencia real:
    `DESIGNTEST nave="Nave de servicio" piezas=13/13 … valida=True`,
    `DESIGNTEST nave="Carga pesada" piezas=6/6 … valida=True`,
    `MENUTEST naves_ejemplo=servicio=13/True,carga=6/True`.
16. **LÍMITE ACEPTADO — la tubería no lleva línea de HUD.** Decidido el
    29/11/2026 (ítem 167). La pieza no tiene estado propio: su definición solo
    declara masa y tolerancias, sin capacidad, empuje ni bandera que leer
    (`PartCatalog.cs:358-367`). Lo único que mueve es el orden del drenaje: la
    lista de tanques se arma con todo tanque unido y la tubería solo desempata
    (`Vessel.cs:1005-1031`), así que el tanque del otro lado del hueco alimenta
    igual sin la pieza (`FuelPipeTests.cs:70-85`). Una línea
    `Tuberia: N conexiones   alcanza M t` diría lo contrario: publicaría como
    «alcanzable por la tubería» un combustible que el motor quema sin ella, y
    contradiría la línea `Combustible`, que ya da el total de la nave
    (`Hud.Telemetry.cs:136`). Las conexiones tampoco son un dato oculto: la vista
    de vuelo dibuja cada pieza unida que el jugador montó
    (`WorldRenderer.cs:360-396`). Dejar la pieza como está es la decisión de
    producto ya tomada (`TODO.md`, ítem 52). El día que la tubería condicione el
    alcance —decisión que sigue sin tomar, `FuelPipeRules.cs:21-24`— la línea
    tendrá qué publicar y este punto se reabre; hoy no hay nada observable que
    medir en vuelo, así que tampoco hay caso de escena que agregar.

## No determinado

- **La ejecución real de los autotests de Godot.** La auditoría original no
  corrió Godot, y esta reauditoría tampoco: no hay evidencia nueva de
  `EDITORTEST` (`Editor.cs:85-89`), `PERFTEST` (`SelfTest.cs:113-117`) ni
  `HUDTEST` (`SelfTest.cs:95-99`). La actualización de la deuda 15 sí ejecutó
  `--design-test`, `--menu-test` y `--autotest` (salidas en esa deuda); los demás
  autotests siguen sin ejecutarse en esta revisión. Las líneas del HUD y sus
  condiciones se determinaron leyendo `Hud.cs`.
- **Que la paleta se pueda desplazar hasta el botón 30 en la ventana del
  jugador.** La existencia de los 30 botones se determina leyendo
  `Editor.cs:602-655`; el `ScrollContainer` mide 210 × alto de la vista
  (`Editor.cs:604-609`) y el desplazamiento es comportamiento de Godot, que no se
  ejecutó.
- **Lectura por pieza del combustible.** El HUD informa el agregado de la nave
  (`Hud.Telemetry.cs:136`), no el de cada tanque. No hay forma de leer un tanque concreto;
  se clasificó como cubierto porque el estado relevante (cuánto queda) es
  legible, pero es una lectura por nave y no por pieza.
- **Si la referencia medida ofrece un indicador equivalente** al del único
  HUD parcial (el puerto de atraque): la auditoría es de este repositorio; no se
  volvió a abrir el referencia.

## Key Learnings

- La paleta no filtra nada y el autotest lo comprueba: el frente «editor» está
  cerrado para las 30. El riesgo real de esta área no es la visibilidad, es la
  economía.
- La carrera ya tiene ingresos: `FlightIncome.Observe` paga 198 por aterrizaje
  después de un despegue de 1000 m, y el HUD muestra `Fondos:`. El catálogo
  completo —3222 de piezas sueltas más 2900 de mejoras— cuesta 6122 y son 25
  aterrizajes; la cifra de 19 contaba solo precios de pieza y la de 26 usaba el
  premio viejo de 196. Las dos cifras vivas las fija `CareerTests.cs:205` y
  `:238-241` (ítem 625).
- El árbol de mejoras sí es una compuerta: `CareerRules.Buy` consulta
  `UpgradeTree.UpgradeForPart` y rechaza las nueve piezas que viajan en una
  mejora. Cinco de las seis mejoras cuestan más que sus piezas, pero con la
  compuerta esa cifra es el precio obligatorio de la capacidad, no una
  alternativa que se pueda esquivar.
- El HUD informa las nueve mecánicas con línea propia: 29 líneas de telemetría,
  22 condicionales, más el aviso temporal y la franja de controles. La energía
  salió del bloque de ruedas; la integridad y el anclaje son marcas de la línea
  de modo (`[dano: …]`, `[anclada]`). El único parcial que queda es el atraque,
  con límite aceptado (deuda 11).
- El estado por pieza sigue sin otro canal visual: `WorldRenderer` pinta por
  categoría (`WorldRenderer.cs:395`), así que la integridad, el paracaídas y el
  giro del anillo se leen en texto, no en la vista de vuelo. El acople ni
  siquiera tiene estado que leer: es una fusión que saca a la otra nave de la
  flota y no deja bandera ni rastro derivable (deuda 11).
- `landing_leg` ya tiene mecánica: `PrecisionLandingRules.ToleranceMultiplier`
  escala la tolerancia de impacto de la pata cuando la mejora está comprada
  (`FlightSimulator.cs:256`). No tiene línea de HUD porque su efecto es pasivo.
- Cubrir el catálogo no exige doce naves: dos diseños agrupados por sentido
  —servicio y carga— montan las doce piezas que faltaban, y el autotest de
  diseño lo fija (`DESIGNTEST ejemplo_piezas=12/12`). Las naves de ejemplo también
  son la forma más barata de que el jugador vea las piezas grandes sin comprarlas
  primero en la carrera.

## Nota de citas (29/11/2026, ítem 247)

Las citas de este documento se revisaron una por una contra el árbol
`ors-citas-cobertura`: se abrió cada archivo citado y se comprobó que el bloque
que nombra la cita empezara en la línea citada. En esa pasada se corrigieron
**90** citas y el resto resolvía. Hoy ninguna cita apunta fuera de su archivo.
Los totales no se copian acá (ítem 263): crecen con el documento y el comando de
abajo los produce.

Conteo y resolución de existencia de cada línea:

`powershell
$c = (Get-Content 'analisis/COBERTURA-PIEZAS.md') -join "`n"
"con_archivo=$([regex]::Matches($c,'\.(cs|tscn|md):\d+').Count) " +
"relativas=$([regex]::Matches($c,'(?<![\w./-]):\d+').Count)"

$doc  = Get-Content 'analisis/COBERTURA-PIEZAS.md' -Raw
$tree = Get-ChildItem -Recurse -Include *.cs,*.tscn,*.md -File |
        Where-Object { $_.FullName -notmatch '\\bin\\|\\obj\\' }
$len  = @{}; $tree | ForEach-Object { $len[$_.Name] = (Get-Content $_.FullName).Count }
$re   = [regex]'[\w./-]+\.(?:cs|tscn|md):(?<a>\d+)(?:-(?<b>\d+))?'
foreach ($m in $re.Matches($doc)) {
  $n = Split-Path ($m.Value.Split(':')[0]) -Leaf
  $b = if ($m.Groups['b'].Success) { [int]$m.Groups['b'].Value } else { [int]$m.Groups['a'].Value }
  if (-not $len.ContainsKey($n) -or $b -gt $len[$n]) { $m.Value }
}
`

Salidas observadas: el primer bloque imprime el total de citas con archivo
explícito y el de relativas `:N`; el segundo no imprime ninguna línea. Esa cifra
no se copia acá porque el documento crece y la copia envejece: el comando es la
fuente. El resolvedor solo prueba que la línea existe; que el bloque empiece ahí
se comprobó leyendo cada archivo citado, que es lo que detectó las citas
derivadas. Quedan sin tocar las citas que están dentro de un «Texto viejo»
—son citas de texto ya retirado, incluidas las que acompañan a la cifra vieja de
19 aterrizajes—: la prosa viva de esa cifra ya dice 26 (ítem 120).
