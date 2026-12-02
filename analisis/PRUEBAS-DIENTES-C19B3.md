# Pruebas dientes de C19-B, tercera tanda

Ítem 668. Tres campañas de C19, una por archivo. La convención que se fija acá es
**`CampaignCnn` = tarjeta** de `analisis/c19/C19-CAMPANAS.md` (no riesgo): cada
encabezado declara a qué riesgo sirve.

| tarjeta | archivo | riesgo | suite | prueba | mutación | rojo observado | restitución | veredicto |
|---|---|---|---|---|---|---|---|---|
| C-10 | `tests/Ors.Core.Tests/CampaignC10Tests.cs` | ninguno de `pre19-matriz.csv`: hueco «anillo de gravedad» de `PRE19-F.md` §2.3 (`:101`) | CampaignC10Tests | `AnilloDeGravedad_PerfilLinealConElRadioYRampaLlegaAlObjetivo` | `Physics/ArtificialGravity.cs:119` el perfil con el radio: `offset.Normalized * (omega * omega * distance)` → `offset.Normalized * (omega * omega)` | FALLO en `CampaignC10Tests.cs:181` (desde `:159`): `aceleracion a d = 2 m (4,9, 0) m/s^2 contra la ley g*d/r = 9,8 m/s^2 en la direccion radial hacia afuera (tolerancia 1,0E-012 relativa): omega 2,213594362118 rad/s, r 2, g 9,8` | SHA-256 `282CB00C91D4CDB6E5568D960F259497F86E483AC384A649B88D0C5551EDC935` de `Physics/ArtificialGravity.cs` antes y después | muerde |
| C-11 | `tests/Ors.Core.Tests/CampaignC11Tests.cs` | ninguno propio: hueco «trasvase inter-nave» de `PRE19-F.md` §2.3 (`:103`), que M-14 (`:82-87`) ata a la fila R07 | CampaignC11Tests | `TrasvaseEntreNaves_MueveElMinimoConservaLaMasaYRechazaSinMutar` | `Physics/DockedTransfer.cs:117` el mínimo con el hueco: `Math.Min(amount, Math.Min(origin.Amount(resource), free))` → `Math.Min(amount, origin.Amount(resource))` | FALLO en `CampaignC11Tests.cs:110` (desde `:155`): `cantidad movida 18 contra 4,5 de la ley (tolerancia 1,0E-012 relativa)` | SHA-256 `7F7171C481C7BB7588EF89C50AD162FE6E0E9A97F9AB31EC288CC9F6DD2171BF` de `Physics/DockedTransfer.cs` antes y después | muerde |
| C-12 | `tests/Ors.Core.Tests/CampaignC12Tests.cs` | **R07** (P0) y **R41**, `pre19-matriz.csv:8` y `:42`; cobertura en `C19-CAMPANAS.md:1331` y `:1342` | CampaignC12Tests | `InerciaDeUnaPlaca_LaNaveYElEscombroDanElNumeroDeLaTabla` | `Parts/Vessel.cs:613` la copia de la nave: `m * (w * w + h * h) / 12.0` → `/ 10.0` | FALLO en `CampaignC12Tests.cs:115`: `inercia de engine_hawk en la nave 2,8 t*m^2 contra 2,333333333333 t*m^2 de m*(w^2+h^2)/12 con w 2, h 2, m 3,5 (PartCatalog.cs:200-201)` | SHA-256 `1C438C57523A41837ABC8F64EF8A10986C0502162CC029E014BDC2BE765370D4` de `Parts/Vessel.cs` antes y después | muerde |

Una tabla de índice con columna `prueba` es, para `cobertura-mutacion.ps1`, una tabla de auditoría: sin columna de veredicto cae en «sin clasificar» y aparece como hueco abierto aunque la auditoría real esté veinte líneas más abajo. La tabla de «Tabla» documenta las seis mutaciones (C-10 y C-11 tienen dos cada una; C-12 también).

**Ninguna de las tres depende de una decisión del propietario**, y la tarjeta lo
declara en su última línea: C-10 en `C19-CAMPANAS.md:664-665` —pasa su propio
`g` a `Toggle`, así que no depende de `GravityRingGravity = 9.8`—, C-11 en
`:709`, C-12 en `:755-756` —el piso de `1e-6` es representación, no física—. La
lista de campañas que sí dependen de una decisión es de dos filas, C-08b y C-13
(`C19-CAMPANAS.md:1180-1186`). Por eso se escribieron las tres y ninguna espera
decisión.

Cada campaña es **una clase y un `[Fact]`**, como pide `C19-CAMPANAS.md:168-172`:
el filtro imprime siempre `Total: 1` y un rojo identifica la campaña sin
ambigüedad. Las tres nacieron verdes: **la campaña es la prueba**, no hubo TDD
artificial.

No se hizo una segunda copia de la tabla del catálogo y no se tocó
`C19CatalogoCongelado.cs`: ninguna de las tres campañas necesita los 39 cuerpos
(C-10 no tiene cuerpo, C-11 trabaja sobre dos naves y C-12 usa la Tierra del
catálogo por defecto como cuerpo central del simulador).

## Lo que mide cada una

- **C-10** mide el perfil de aceleración del anillo contra la ley que el jugador
  observa, `a(d) = g·d/r`, evaluada en `d = r`, `r/2` (magnitud y sentido, con el
  centro del anillo fuera del origen para que el parámetro no sea decorativo) y
  los cortes exactos `d = 0` y `d = 1,01·r`. La segunda mitad mide la rampa: a
  1,0 s vale la mitad de `sqrt(9,8/2) = 2,21359 rad/s` y a 2,0 s el objetivo. No
  pasa por `SpinRate` ni por `omega²·d` calculado con el `omega` del código.
- **C-11** mide la primitiva `DockedTransfer.Move` con los números del fixture:
  `min(pedido 20, disponible 18, hueco 4,5) = 4,5`, conservación del combustible
  y de la masa de las dos naves, dos rechazos (cantidad 0 y destino lleno) que no
  mutan **campo por campo** —masa, masa seca, combustible, centro de masa,
  inercia y la cantidad de cada pieza, con `:R`— y la regla de selección: con dos
  tanques en el destino se usa el de menor `GridY` con hueco, que vale 1 t.
  Ejerce `Move`, no `TryTransfer`: la guarda de atraque depende de los umbrales
  que la campaña C-13 deja bloqueados por decisión del propietario
  (`C19-CAMPANAS.md:1185`), y `Move` no valida atraque (`DockedTransfer.cs:73-75`).
- **C-12** mide la inercia de las cuatro placas del fixture por los tres lados de
  la tarjeta: la tabla congelada con `m·(w² + h²)/12` evaluada en la prueba, una
  nave de una sola pieza por pieza (`Vessel.Inertia`) y el escombro que deja
  `SeparateStage` (`Debris.Body.Inertia`). Afirma además el conjunto de
  escombros —`engine_hawk`, `tank_2x4`, `decoupler_2x1`— y que la sonda queda en
  la nave.

## Tolerancias

Las tres son alcanzables; ninguna hubo que rederivar. Se deja la cuenta al lado
porque una tolerancia sin cuenta no se puede auditar:

- **C-10 · 1e-12 relativa.** Una raíz y dos productos en el perfil (≤ 6 `u` =
  6,6e-16) y 40 sumas de `dt` en la rampa (4,4e-15). Un `omega = g/r` en vez de
  `sqrt(g/r)` daría `a(r) = 4,9`: un factor 2, doce órdenes por encima.
- **C-11 · 1e-12 relativa.** Una resta y una suma sobre magnitudes de orden 10 t,
  con los mismos `double` a los dos lados; los rechazos se contrastan exactos
  porque no mutan nada.
- **C-12 · 1e-14 relativa, con la forma cerrada.** La tabla **no copia los
  literales impresos** de la tarjeta (`2.33333`, `33.33333`, `0.16667`): esos
  cinco decimales difieren hasta 2,0e-5 y no soportarían ni `1e-14`
  (`C19-TOLERANCIAS.md:231-247`). La prueba evalúa `m·(w² + h²)/12` con los
  literales del catálogo, que es la ley, y con las dos expresiones escritas
  igual la diferencia esperada es 0; el margen de `1e-14` se compra contra una
  reescritura futura de una de las dos copias (`C19-TOLERANCIAS.md:195-229`).

## Tabla

`rama` es el código mutado; `corrida` cita la línea de la aserción que falló.
Cada mutación se aplicó sola, se compiló con el `.csproj` absoluto, se corrió el
filtro de la campaña y se restauró el texto original antes de la siguiente.

| # | suite | prueba | rama | mutación | corrida | rojo observado | veredicto |
|---|---|---|---|---|---|---|---|
| 1 | CampaignC10Tests | `AnilloDeGravedad_PerfilLinealConElRadioYRampaLlegaAlObjetivo` | `Physics/ArtificialGravity.cs:119` el perfil con el radio | `offset.Normalized * (omega * omega * distance)` → `offset.Normalized * (omega * omega)` | FALLO en `CampaignC10Tests.cs:181` (desde `:159`) | `aceleracion a d = 2 m (4,9, 0) m/s^2 contra la ley g*d/r = 9,8 m/s^2 en la direccion radial hacia afuera (tolerancia 1,0E-012 relativa): omega 2,213594362118 rad/s, r 2, g 9,8` | muerde |
| 2 | CampaignC10Tests | idem | `Physics/ArtificialGravity.cs:424-425` la pendiente de la rampa | `reference / SpinUpSeconds * deltaTime` → `... * 2.0` | FALLO en `CampaignC10Tests.cs:139` | `giro a 1,0 s 2,213594362118 rad/s contra la mitad del objetivo 1,106797181059 rad/s (tolerancia 1,0E-012 relativa): g 9,8, r 2` | muerde |
| 3 | CampaignC11Tests | `TrasvaseEntreNaves_MueveElMinimoConservaLaMasaYRechazaSinMutar` | `Physics/DockedTransfer.cs:117` el mínimo con el hueco | `Math.Min(amount, Math.Min(origin.Amount(resource), free))` → `Math.Min(amount, origin.Amount(resource))` | FALLO en `CampaignC11Tests.cs:110` (desde `:155`) | `cantidad movida 18 contra 4,5 de la ley (tolerancia 1,0E-012 relativa)` | muerde |
| 4 | CampaignC11Tests | idem | `Physics/DockedTransfer.cs:109` la selección del tanque de destino | `.OrderBy(p => p.GridY)` → `.OrderByDescending(p => p.GridY)` | FALLO en `CampaignC11Tests.cs:110` (desde `:189`) | `cantidad movida al tanque de menor GridY 4,5 contra 1 de la ley (tolerancia 1,0E-012 relativa)` | muerde |
| 5 | CampaignC12Tests | `InerciaDeUnaPlaca_LaNaveYElEscombroDanElNumeroDeLaTabla` | `Parts/Vessel.cs:613` la copia de la nave | `m * (w * w + h * h) / 12.0` → `/ 10.0` | FALLO en `CampaignC12Tests.cs:115` | `inercia de engine_hawk en la nave 2,8 t*m^2 contra 2,333333333333 t*m^2 de m*(w^2+h^2)/12 con w 2, h 2, m 3,5 (PartCatalog.cs:200-201)` | muerde |
| 6 | CampaignC12Tests | idem | `Physics/FlightSimulator.cs:1247` la copia del escombro | `part.CurrentMass * (w * w + h * h) / 12.0` → `/ 10.0` | FALLO en `CampaignC12Tests.cs:156` | `inercia del escombro engine_hawk 2,8 t*m^2 contra 2,333333333333 t*m^2 de la tabla (PartCatalog.cs:200-201)` | muerde |

Las filas 1 y 2 atacan las dos mitades de C-10 por separado (perfil y rampa). En
C-11 la fila 3 rompe el tope por el hueco del destino y la fila 4 la regla de
selección: la conservación sola no distingue un trasvase desde el tanque
equivocado, y de eso se ocupa la fila 4. En C-12 cada fila ataca **una** de las
dos copias: la 5 la de `Vessel`, la 6 la de `FlightSimulator`, que es la deuda
R41 y la razón por la que la tarjeta pide las tres rutas.

## Evidencia literal

Campañas verdes, cada una por separado con el `.csproj` absoluto:

`text
dotnet test <repo>-worktrees\ors-c19-b3\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignC10Tests"
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 39 ms - Ors.Core.Tests.dll (net8.0)

--filter "FullyQualifiedName~CampaignC11Tests"
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 22 ms - Ors.Core.Tests.dll (net8.0)

--filter "FullyQualifiedName~CampaignC12Tests"
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 48 ms - Ors.Core.Tests.dll (net8.0)
`

Suite completa al cerrar (1207 = 1204 de línea base + los tres `[Fact]` nuevos):

`text
dotnet test <repo>-worktrees\ors-c19-b3\tests\Ors.Core.Tests\Ors.Core.Tests.csproj
  Correctas! - Con error:     0, Superado:  1207, Omitido:     0, Total:  1207, Duración: 4 s - Ors.Core.Tests.dll (net8.0)
`

Verificación completa, con `Get-Process Godot*` en 0 antes y después:

`text
pwsh -NoProfile -File tools/verify.ps1
  [verde] suite OK (codigo 0)
  [verde] verificacion COMPLETA en verde: build, suite y 28 verificaciones de escena.
  VERIFY_EXIT=0
`

La primera corrida de `verify.ps1` cerró con código 2 —
«el arnes no pudo correr 1 verificacion(es) de escena»— aunque las 28 escenas y
la suite salieron en verde. El registro de esa corrida
(`analisis/ejecuciones/20261201T224505Z-c922370c`) deja tres hechos medidos: los
30 pasos tienen `codigo: 0` y `termino: si`, las 28 líneas de veredicto dicen
`OK (codigo 0)`, y `ventana_archivos_jugador: intactos`. Como la escena con
ventana quedó contada `OK`, el aviso no salió de `verify.ps1:1310-1317` —que
marca la escena `ARNES` cuando no la lanza— sino de la comprobación de procesos
vivos posteriores (`verify.ps1:1373-1380`), que suma a la columna del arnés sin
cambiar el estado de la escena. El registro no deja determinar de quién era el
proceso; en una comprobación posterior la máquina tenía dos procesos
`Godot_v4.7.2-stable_mono_win64` con `StartTime 23:47:09`, anteriores al inicio
de la corrida siguiente (`inicio_utc: 2026-12-01T22:47:39Z`), y desaparecieron
solos unos segundos después. Las dos repeticiones, con `Get-Process Godot*` en 0
antes y después, dieron verde completo: el código 2 no era una regresión de esta
unidad.

## `src/` idéntico

Las seis mutaciones se revirtieron escribiendo de vuelta el texto original. El
SHA-256 de cada archivo es el mismo antes de la primera y después de la última:

`text
Physics/ArtificialGravity.cs   282CB00C91D4CDB6E5568D960F259497F86E483AC384A649B88D0C5551EDC935
Physics/DockedTransfer.cs      7F7171C481C7BB7588EF89C50AD162FE6E0E9A97F9AB31EC288CC9F6DD2171BF
Parts/Vessel.cs                1C438C57523A41837ABC8F64EF8A10986C0502162CC029E014BDC2BE765370D4
Physics/FlightSimulator.cs     013349592056F94E1D99C1E310174C0060F9889AC4207B8F5D109DA5E02C6420
`

## Recuento

| veredicto | mutaciones | filas |
|---|---:|---:|
| detectadas (al menos un rojo observado) | 6 | 6 |
| supervivientes | 0 | 0 |
| inválidas (no compilan o rompen el arnés) | 0 | 0 |
| **total** | **6** | **6** |

Las tres suites nuevas quedan con al menos una fila de auditoría, así que el
índice de suites auditadas no pierde el `158 / 158` que recuperó el ítem 659.

## Key Learnings

- **C-10 y C-11 no cierran una fila de la matriz.** Las dos nacen de la tabla de
  «oráculos que faltan» de `PRE19-F.md` §2.3 (`:101` y `:103`), y la tabla de
  cobertura de `C19-CAMPANAS.md` §4 no las lista porque no hay fila de riesgo que
  cerrar: lo que cierran es un hueco de oráculo. Declararlo en el encabezado
  evita que C19-R las busque por un riesgo que no existe.
- **La tabla de C-12 no se puede copiar como está impresa.** Con cinco decimales,
  el separador de `decoupler_2x1` difiere 2,0e-5 de la forma cerrada, y `1e-14`
  sería imposible. La campaña evalúa la ley con los literales del catálogo, que es
  lo que `C19-TOLERANCIAS.md` §3.3 exige; el resto de la tarjeta no cambia.
- **El arnés puede cerrar en 2 con todo verde.** Las 28 escenas y la suite
  salieron en verde y la columna del arnés sumó uno por procesos Godot vivos en
  el momento de la comprobación. Mientras haya escenas de varias unidades en la
  misma máquina, ese rojo no distingue una regresión de una superposición; la
  repetición con la máquina en 0 antes y después es la que decide.
