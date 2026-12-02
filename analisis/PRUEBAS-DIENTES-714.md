# Pruebas dientes de 714 — entrar en rieles no cortaba el acelerador

Ítem 714. El hallazgo es de C19-C (`analisis/c19/C19-C-RESULTADOS.md:173-179`):
`Advance` no mira `Throttle` antes de congelar la órbita y `AdvanceOnRails` no
consume combustible, así que un pedido de empuje bajo rieles no se simula ni se
avisa. El jugador cree que acelera y no acelera.

La prueba es `tests/Ors.Core.Tests/RailsSafetyTests.cs`
(`ElAceleradorPedido_BajoRieles_SeCortaYAvisa`, línea 209) y su pareja de
preservación (`ElAceleradorPedido_EnFisica_EmpujaSinAviso`, línea 254): en vuelo
físico el pedido se respeta, gasta propelente y no publica motivo.

## La salida elegida, con la evidencia

Se implementó la salida **(a): cortar el acelerador al entrar en rieles**. La (b)
—simulación reducida con aviso— queda descartada por la regla de la unidad: no se
cambia la física de rieles, sólo qué pasa con el acelerador pedido.

El corte va acompañado del motivo, y no es un adorno. La evidencia de que el
corte mudo no alcanza:

- El HUD no tiene indicador de acelerador: `.Throttle` en `game/` sólo aparece en
  la copia de ejes (`Main.cs:2041`), en el sonido (`AudioSystem.cs:118`) y en las
  autopruebas. No hay barra que el jugador vea bajar.
- El sonido del motor ya está apagado bajo rieles por diseño
  (`AudioSystem.cs:113-118`: `Mode != FlightMode.Physics` devuelve 0), así que hoy
  el jugador no tiene NINGUNA señal de que el pedido sigue puesto.
- El patrón del árbol para un pedido que el paso no puede aplicar es publicar el
  motivo y anunciarlo una vez por transición: `TractionRejection`
  (`FlightSimulator.cs:232-246`), el motivo de tracción en vuelo físico
  (`FlightSimulator.cs:976-998`) y su anuncio (`Main.cs:979-983`,
  `Main.cs:1736-1749`).

Por eso el cambio es: el paso de rieles corta el pedido y publica
`ThrottleRejection` (`FlightSimulator.cs:259`, `:1479-1480`), el paso de física
limpia el motivo (`FlightSimulator.cs:566`), y la escena lo anuncia con el mismo
`AnnounceRejection` de la tracción (`Main.cs:999`). La física de rieles no se
tocó: la conica, el consumo y los subsistemas quedan igual.

## Mutación

| # | unidad | archivo | suite | prueba | mutación | rojo observado | restitución | veredicto |
|---|---|---|---|---|---|---|---|---|
| 1 | 714 | `src/Ors.Core/Physics/FlightSimulator.cs` | RailsSafetyTests | `ElAceleradorPedido_BajoRieles_SeCortaYAvisa` | se quita el corte del paso de rieles: `ThrottleRejection = Throttle != 0.0 ?...: null; Throttle = 0.0;` → `ThrottleRejection = null;` | FALLO en `RailsSafetyTests.cs:234`: `Assert.Equal Failure: Values are not within 9 decimal places Expected: 0 (rounded from 0) Actual: 1 (rounded from 1)` | se restituye el bloque y `dotnet build Ors.slnx -t:Rebuild` deja `Ors.Core.dll` en `597BF955E77F3477D0C4750A1CD2340843AB5724E43B5D642147FF3C4DD6C23A`, el mismo hash de la corrida verde | muerde |

## Recuento

| veredicto | mutaciones | filas |
|---|---:|---:|
| detectadas (al menos un rojo observado) | 1 | 1 |
| supervivientes | 0 | 0 |
| inválidas (no compilan o rompen el arnés) | 0 | 0 |
| **total** | **1** | **1** |

## Lo que esta prueba no puede morder

- **El anuncio en el HUD.** El motivo lo cubre el núcleo (la prueba lo afirma con
  el texto exacto), pero que `Main` lo muestre una sola vez por transición no se
  mide acá: sería una autoprueba de escena y la unidad no la trae.
- **El sonido.** `AudioSystem.EngineLevel` ya devolvía 0 bajo rieles antes del
  cambio; que siga en 0 no distingue el corte.

## Evidencia literal

Rojo de la prueba nueva, antes del corte (el mismo rojo que deja la mutación):

`text
dotnet test <repo>-worktrees\ors-acelerador-rieles\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~ElAceleradorPedido_BajoRieles_SeCortaYAvisa"
  Con error Ors.Core.Tests.RailsSafetyTests.ElAceleradorPedido_BajoRieles_SeCortaYAvisa [647 ms]
   Assert.Equal Failure: Values are not within 9 decimal places
  Expected: 0 (rounded from 0)
  Actual:   1 (rounded from 1)
  Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 647 ms - Ors.Core.Tests.dll (net8.0)
`

Verde, la clase entera y la suite:

`text
dotnet test <repo>-worktrees\ors-acelerador-rieles\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~RailsSafetyTests"
  Correctas! - Con error:     0, Superado:     8, Omitido:     0, Total:     8, Duración: 240 ms - Ors.Core.Tests.dll (net8.0)

dotnet test <repo>-worktrees\ors-acelerador-rieles\tests\Ors.Core.Tests\Ors.Core.Tests.csproj
  Correctas! - Con error:     0, Superado:  1236, Omitido:     0, Total:  1236, Duración: 9 s - Ors.Core.Tests.dll (net8.0)
`

Son 1234 de base más las dos de esta unidad.

Verificación completa (la primera corrida, `20261202T060827Z-84bf77ce`, quedó en
rojo por un fallo ajeno a esta unidad: `LocalizationTests.LasClavesDeLosCuatroBloques_ExistenEnLosDosIdiomasYCambian`
en `LocalizationTests.cs:257`, una carrera sobre el estado global
`Localization.Current`, `Localization.cs:890-902`; la corrida de cierre del mismo
binario, y tres corridas seguidas de la suite, dan verde):

`text
pwsh -NoProfile -File <repo>-worktrees\ors-acelerador-rieles\tools\verify.ps1
  [verde] build OK (codigo 0)
  [verde] suite OK (codigo 0)
  [verde] verificacion COMPLETA en verde: build, suite y 28 verificaciones de escena.
  veredicto: --band-test = OK (codigo 0) BANDTEST OK
  veredicto: --mixed-test = OK (codigo 0) MIXEDTEST OK
  veredicto: --f9-test = OK (codigo 0) F9TEST OK
  cuenta_escenas: OK: 28
  codigo_puerta: 0
  id de la corrida: 20261202T061237Z-84bf77ce
`

Godot: 0 procesos antes de la corrida de cierre y 0 después. La corrida anotó
procesos ajenos de otras unidades (`escena_band-test_archivos_jugador_ajenos` y
siguientes); los archivos del jugador quedaron `intacto` en las 28 escenas.
