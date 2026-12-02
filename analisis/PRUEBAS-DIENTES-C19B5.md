# Pruebas dientes de C19-B, quinta tanda

Ítem 677. Las tres campañas que el dictamen `analisis/c19/C19-R.md` contó como
ausentes (**C-01**, **C-14** y **C-08a**), más la separación de **C-16** en dos
casos para que cada mitad tenga su propio rojo.

La campaña es la prueba: las tres nacieron verdes porque miden comportamiento
que ya existe. No hubo TDD artificial; el rojo se observa en la fila de mutación
de cada una. **`src/` no se tocó**: las cuatro mutaciones son del lado de la
prueba (el oráculo), como en `PRUEBAS-DIENTES-C19B4.md`.

| # | campaña | archivo | riesgo | suite | prueba | mutación | rojo observado | restitución | veredicto |
|---|---|---|---|---|---|---|---|---|---|
| 1 | C-01 | `tests/Ors.Core.Tests/CampaignC01Tests.cs` | sin fila en `pre19-matriz.csv`: hueco de energía en 40 cuerpos de `PRE19-F.md` 4 | CampaignC01Tests | `EnergiaEspecifica_SeConservaEnVueloLibreSobreLosCuarentaCuerpos` | `CampaignC01Tests.cs` oráculo `Energy`: `v^2/2 - mu/r` → `v^2/2 + mu/r` (signo del potencial) | FALLO en `CampaignC01Tests.cs:195`: `cuerpo Sun, e = 0,9, rp = 4,178E+7 m: la energia se movio 2,316E+7 J/kg en 200 pasos de 0,05 s contra una cota de 7,355E+4 J/kg (eps inicial 1,393E+10 J/kg, mu = 2,9942E+17 m^3/s^2)` | `src/` sin tocar; el texto de la prueba vuelve a su original y el filtro de las cinco campañas da `Superado: 5` | muerde |
| 2 | C-14 | `tests/Ors.Core.Tests/CampaignC14Tests.cs` | sin fila en `pre19-matriz.csv`: rieles y física desde el mismo estado | CampaignC14Tests | `RielesYFisica_DesdeElMismoEstado_DanLaEnergiaDeLosElementos` | `CampaignC14Tests.cs` oráculo de los elementos: `a = rp/(1-e)` → `a = rp` en `expected = -mu/(2a)` | FALLO en `CampaignC14Tests.cs:127`: `fisica C-14: la energia medida -3,07075E+4 J/kg se aparta de la de los elementos -5,117917E+4 J/kg mas de la cota 1,066E+3 J/kg (T 4386,203 s, dt 0,05 s, rp 103800 m)` | `src/` sin tocar; el texto de la prueba vuelve a su original y el filtro de las cinco campañas da `Superado: 5` | muerde |
| 3 | C-08a | `tests/Ors.Core.Tests/CampaignC08aTests.cs` | **R15** (P1), `pre19-matriz.csv:16`: el valor del equilibrio térmico | CampaignC08aTests | `EquilibrioTermico_DaElValorDeLaLeyEnElDescensoYEnElTecho` | `CampaignC08aTests.cs` oráculo `RawTemperature`: exponente de densidad `1/2,2` → `1/2,0` | FALLO en `CampaignC08aTests.cs:115`: `equilibrio C-08a a h = 20000 m y 600 m/s: la ley da 132,386635 grados (cruda 232,386635), el modelo dio 300,982025; rama: descenso radial sin bonus, termino constante -100 y techo (2100) sin atar` | `src/` sin tocar; el texto de la prueba vuelve a su original y el filtro de las cinco campañas da `Superado: 5` | muerde |
| 4 | C-16 (entrada) | `tests/Ors.Core.Tests/CampaignC16Tests.cs` | **R16**, `pre19-matriz.csv:17`: la mitad de entrada no tenía rojo propio | CampaignC16Tests | `LaEntradaEnLaEsferaDeInfluencia_NoSeSalteaConWarpMaximo` | `CampaignC16Tests.cs` oráculo de la entrada: `entryTime = (x0*cosAlpha - halfChord)/v` → `(x0*cosAlpha + halfChord)/v` (se toma el instante de salida por el de entrada) | FALLO en `CampaignC16Tests.cs:281` (desde `:103`): `entrada C-16: el cambio de cuerpo tiene que caer en el cruce de entrada: t_entrada del oraculo 1825,9 s, medido 448,2 s, diferencia 1377,7 s contra un paso de rejilla de 195,3 s` | `src/` sin tocar; el texto de la prueba vuelve a su original y el filtro de las cinco campañas da `Superado: 5` | muerde |

**La fila 4 es del oráculo, no de producción, y hay que leerla así.** Con `src/`
fuera de la superficie de esta unidad no se puede aplicar la mutación de
`FlightSimulator.cs:1375` que sí está observada en `PRUEBAS-DIENTES-C16.md:348`
(mitad de salida). La fila 4 demuestra que la aserción del instante de la mitad
de entrada está viva y que su rojo ya no lo absorbe la salida: el defecto de
producción de la entrada seguía con evidencia de oráculo, no con un diente de
producción aislado. **Ese riesgo quedó cerrado por el ítem 685**, que sí mutó
`src/` contra las dos mitades (ver el anexo de `PRUEBAS-DIENTES-C16.md`, filas 32
a 35). El texto de arriba se conserva como lo que era cuando se escribió: la
fila 4 sigue midiendo el instante del oráculo, y el diente de producción de la
entrada es la fila 32, con `FlightSimulator.cs:1375` mutado y rojo en
`CampaignC16Tests.cs:269`.

## Qué mide cada una y a qué riesgo sirve

- **C-01** mide la energía específica en caída libre sobre los **40 cuerpos** del
  catálogo, con la fórmula `eps = v^2/2 - mu/r` escrita en la prueba y
  `mu = g·R^2` de los literales. La tabla congela por cuerpo el radio, la
  gravedad, la altura de atmósfera y la `e_max` de `C19-CAMPANAS.md` 3.1; la
  guarda `|eps| >= 20·cota` impide que la aserción sea vacua. sirve al hueco de
  `PRE19-F.md` 4, que hoy solo está medido en la Luna
  (`FlightPropertyTests.cs:189`).
- **C-14** mide que la ruta de física y la de rieles, desde el mismo estado y a
  igual `T`, dan la energía de los elementos `-mu/(2a)`: la física dentro de
  `5·T·dt·mu^2/rp^4` (1 066 J/kg, 3,5 %) y los rieles dentro de `1e-12`
  relativa (3,07e-8 J/kg). La segunda mitad pide 10 períodos en **una** llamada
  y verifica que el estado queda en `OnRails` con `RailsOrbit` no nulo.
- **C-08a** mide el **valor** del equilibrio térmico, no la pendiente: la
  fórmula de las filas 7 a 9 escrita en la prueba da **300,98** grados a
  `h = 20 000 m` y 600 m/s, y **300,00** en la muestra donde ata el techo. Es
  **R15** (P1).

## C-08a no depende de D-6

Verificado en el dictamen y en el código: `ThermalModel.Equilibrium`
(`src/Ors.Core/Physics/ThermalModel.cs:313-364`) no lee `CoolingTau`; la
exponencial de 30 s vive en `ThermalModel.Approach` (`:422`), que esta campaña no
llama. El descuento de ascenso de 2,5 (`:333-336`) tampoco entra: la muestra es un
**descenso radial**, así que `vertical < 0` y no hay bonus. La partición de
`C19-CAMPANAS.md:659-708` es correcta: la mitad bloqueada es la trayectoria
(C-08b, D-6/D-03), no el equilibrio.

**Discrepancia documental, no tocada:** la tarjeta atribuye el bloqueo de C-08b a
`D-03/D-04` (`C19-CAMPANAS.md:253`) y el dictamen a `D-6`
(`C19-R.md:550-551`); `DECISIONES-PENDIENTES.md:183` identifica `D-6` con
`D-03`, así que las dos citas hablan de lo mismo. No se editó la tarjeta.

## C-16: una mitad por caso

`CampaignC16Tests` tenía las dos mitades en un solo `[Fact]`; el rojo de la
salida corría primero y absorbía el de la entrada. Ahora:

- `ElCruceDeLaEsferaDeInfluencia_NoSeSalteaConWarpMaximo` conserva el nombre y
  ejecuta **solo la salida**, que es la mitad que ya estaba auditada por
  `PRUEBAS-DIENTES-C16.md:348`; esa fila sigue resolviendo.
- `LaEntradaEnLaEsferaDeInfluencia_NoSeSalteaConWarpMaximo` ejecuta **solo la
  entrada**, con su fila 4.

## Evidencia literal

Las cinco pruebas (tres campañas nuevas y las dos mitades de C-16), con el
`.csproj` absoluto:

`text
dotnet test <repo>-worktrees\ors-c19-b5\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignC01|FullyQualifiedName~CampaignC08a|FullyQualifiedName~CampaignC14|FullyQualifiedName~CampaignC16"
  Correctas! - Con error:     0, Superado:     5, Omitido:     0, Total:     5, Duración: 419 ms - Ors.Core.Tests.dll (net8.0)
`

Suite completa (`1213` de base + tres campañas + la mitad nueva de C-16):

`text
dotnet test <repo>-worktrees\ors-c19-b5\tests\Ors.Core.Tests\Ors.Core.Tests.csproj
  Correctas! - Con error:     0, Superado:  1217, Omitido:     0, Total:  1217, Duración: 5 s - Ors.Core.Tests.dll (net8.0)
`

Verificación completa, con `Get-Process Godot*` en 0 antes y después:

`text
pwsh -NoProfile -File <repo>-worktrees\ors-c19-b5\tools\verify.ps1
  [verde] verificacion COMPLETA en verde: build, suite y 28 verificaciones de escena.
  id de la corrida: 20261201T232243Z-11db3c92
  Godot antes: 0
  Godot después: 0
`

## Recuento

| veredicto | mutaciones | filas |
|---|---:|---:|
| detectadas (al menos un rojo observado) | 4 | 4 |
| supervivientes | 0 | 0 |
| inválidas (no compilan o rompen el arnés) | 0 | 0 |
| **total** | **4** | **4** |

## `src/` sin tocar

Las cuatro mutaciones se aplicaron y revirtieron sólo en los archivos de prueba.
`src/` no se modificó en ningún momento de la unidad; tampoco se tocó
`C19CatalogoCongelado.cs` (C-01 congela su propia tabla de dominio con los cuatro
datos que necesita por cuerpo; no duplica los literales de órbita de la tabla
compartida). No se tocó `C19-CAMPANAS.md` ni otro informe.
