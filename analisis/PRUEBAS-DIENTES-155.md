# Pruebas dientes de las seis suites de los ítems 604, 605 y 606

**Orbital Rocket Simulator (ORS).** Build. Launch. Explore.
Unidad `ors-dientes-155` · `<repo>-worktrees\ors-dientes-155` · 01/12/2026.

Ítem 608. `tools/cobertura-mutacion.ps1` medía **149 / 155** suites con auditoría y
nombraba seis sin ninguna fila: `FuzzSolarSystemTests` (7 pruebas),
`FuzzStructureTests` (2), `PropertyActivationZoneTests` (3),
`PropertyCollisionTests` (2), `PropertyCareerFundsTests` (2) y
`ClavesUsadasEnElJuegoTests` (2). Son **18 pruebas**. Con este informe las seis
entran al índice y la cifra pasa a **155 / 155**, con **0** suites sin auditar y
`Huecos abiertos (0)`.

Las tres suites de propiedades se atacaron por los dos lados: se mutó la rama del
núcleo que la prueba vigila y se mutó el oráculo de la prueba. El primer lado dice
si la prueba detecta un error de producción; el segundo dice si la aserción lee el
oráculo o pasa por casualidad. Cuatro filas son del oráculo (15, 16, 19 y 22) y las
cuatro caen.

Método por fila: (1) una edición en `src/` o en la propia prueba; (2) `dotnet test`
del `.csproj` **absoluto** con `--filter "FullyQualifiedName~<Suite>.<Prueba>"`
(una corrida por mutación, que compila antes de correr); (3) restauración por copia
byte a byte del archivo leído antes de mutar y comparación de SHA-256; (4)
`dotnet build -t:Rebuild` al cerrar. Nunca hubo dos mutantes a la vez.
**22 mutaciones distintas, 23 corridas y 23 restauraciones**, y las 23 dieron el
SHA-256 del archivo idéntico al de la línea base.

## Inventario de ramas

`lineas` es el rango del método en el archivo de prueba final; `rama` es el código
que ese método mira.

| grupo | metodo | lineas (archivo:linea) | rama vigilada |
|---|---|---|---|
| FuzzSolarSystemTests | `CampanaDeSistemas_SoloRechazaConSolarSystemException` | `FuzzSolarSystemTests.cs:138-151` | `SolarSystemLoader.FromJson` traduce `JsonException` a `SolarSystemException` (`:418-425`); la campaña cuenta como fallo cualquier otra excepción (`:192-195`) |
| FuzzSolarSystemTests | `CampanaDeSistemas_DejaUnSistemaFinito` | `FuzzSolarSystemTests.cs:158-171` | `RequireFinite` (`:520-528`) sobre las catorce magnitudes que la campaña desborda a `1e400` |
| FuzzSolarSystemTests | `UnSistemaValido_SeSigueLeyendoIgualQueAntes` | `FuzzSolarSystemTests.cs:339-355` | la copia de `Radius` y `Gravity` del archivo al cuerpo (`:274-283`) |
| FuzzSolarSystemTests | `UnCicloDeJerarquia_SeRechaza` | `FuzzSolarSystemTests.cs:366-380` | `RequireAcyclicHierarchy` (`:488-508`) |
| FuzzSolarSystemTests | `UnSemiejeMayorNoFinito_SeRechaza` | `FuzzSolarSystemTests.cs:391-409` | el guarda del semieje mayor (`:343-347`) y su motivo |
| FuzzSolarSystemTests | `UnaMagnitudDelCuerpoNoFinita_SeRechaza` | `FuzzSolarSystemTests.cs:415-433` | el guarda de `MaxTerrainHeight` (`:289`) |
| FuzzSolarSystemTests | `UnaAtmosferaNoFinita_SeRechaza` | `FuzzSolarSystemTests.cs:432-453` | el guarda de `Atmosphere.Height` (`:307`) |
| FuzzStructureTests | `CampanaDeRejillas_ProduceEstructurasCoherentes` | `FuzzStructureTests.cs:121-188` | el informe de desconectadas (`PartStructure.cs:157-170`) y el oráculo del componente conexo (`:256-263`) |
| FuzzStructureTests | `UnPlanoApilado_SeSigueValidandoIgualQueAntes` | `FuzzStructureTests.cs:286-298` | el contacto de arista de `GridRect.Touches` (`PartStructure.cs:39-43`) |
| ClavesUsadasEnElJuegoTests | `LasClavesQueUsaElJuego_ExistenEnLasDosTablas` | `ClavesUsadasEnElJuegoTests.cs:63-139` | las dos tablas de `Localization` (`:67-887`) |
| ClavesUsadasEnElJuegoTests | `LosMotivosDelAborto_TienenSuClaveYUnSoloDueno` | `ClavesUsadasEnElJuegoTests.cs:156-186` | `AbortRules.ReasonKey` (`:283-290`) |
| PropertyActivationZoneTests | `MatrizEstadoAccion_CadaEstadoOfreceSoloLaAccionDeSuFila` | `PropertyActivationZoneTests.cs:293-324` | las cinco ramas de `Collect` (`ActivationZone.cs:233-273`) y la elección de servicio de `BaseZone` (`:323-339`) |
| PropertyActivationZoneTests | `MatrizEstadoAccion_DevuelveElResultadoDeSuFilaYElRechazoNoMutaNada` | `PropertyActivationZoneTests.cs:331-363` | el motivo exacto que la prueba arma con `Resolver` (`:822-835`) |
| PropertyActivationZoneTests | `DespuesDeCadaAccion_LaZonaQueQuedaEsLaDeLaTabla` | `PropertyActivationZoneTests.cs:372-413` | `TryReleaseBase` (`ActivationZone.cs:585-590`) |
| PropertyCollisionTests | `ChoqueInelastico_ConservaElMomentoYLaRestitucionValeCero` | `PropertyCollisionTests.cs:141-228` | el impulso inelastico (`VesselCollision.cs:130-139`) y el oráculo `InelasticOracle` (`:103-118`) |
| PropertyCollisionTests | `ContactoQueSeSepara_NoAplicaImpulsoYDejaLasVelocidadesIntactas` | `PropertyCollisionTests.cs:235-266` | la guarda de separación (`VesselCollision.cs:134`) |
| PropertyCareerFundsTests | `ComprasYPremios_ConservanLosCreditosYElSaldoNuncaEsNegativo` | `PropertyCareerFundsTests.cs:111-207` | `Award` (`CareerRules.cs:225-237`), el gasto de `Buy` (`:165-171`) y la tabla de bases del oráculo (`PropertyCareerFundsTests.cs:75-87`) |
| PropertyCareerFundsTests | `ElPrecioExactoAlcanzaYUnCreditoMenosSeRechazaSinTocarNada` | `PropertyCareerFundsTests.cs:214-248` | el borde del saldo en `Buy` (`CareerRules.cs:165-171`) |

## Tabla

`rama` es el código mutado; `(oráculo)` marca la mutación del lado de la prueba.
`corrida` cita la línea de la aserción que falló, con el archivo de prueba de hoy.

| # | suite | prueba | rama | mutación | corrida | rojo observado | veredicto |
|---|---|---|---|---|---|---|---|
| 1 | FuzzSolarSystemTests | FuzzSolarSystemTests.CampanaDeSistemas_SoloRechazaConSolarSystemException | `SolarSystemLoader.cs:422` la traducción del JSON inválido | `catch (JsonException error)` → `catch (FormatException error)` | FALLO en `FuzzSolarSystemTests.cs:150` | `SolarSystemLoader.FromJson: 47 caso(s) fuera del contrato (semilla 20261201, 100 casos).` / `vacio: 1 problema(s); muestra: vacio: excepción inesperada JsonException: The input does not contain any JSON tokens.` | muerde |
| 2 | FuzzSolarSystemTests | FuzzSolarSystemTests.CampanaDeSistemas_DejaUnSistemaFinito | `SolarSystemLoader.cs:522` el guarda de finitud | `if (!double.IsFinite(value))` → `if (value == double.NegativeInfinity)` | FALLO en `FuzzSolarSystemTests.cs:170` | `SolarSystemLoader.FromJson: 34 caso(s) fuera del contrato (semilla 20261201, 100 casos).` / `no-finito-TimewarpHeight: 3 problema(s); muestra: no-finito-TimewarpHeight: 'Sun' quedó con altura de warp ∞` | muerde |
| 3 | FuzzSolarSystemTests | FuzzSolarSystemTests.UnSistemaValido_SeSigueLeyendoIgualQueAntes | `SolarSystemLoader.cs:283` la gravedad que se copia al cuerpo | `system.Add(entry.Code, entry.Radius, entry.Gravity)` → `..., entry.Gravity * 2.0)` | FALLO en `FuzzSolarSystemTests.cs:351` | `Assert.Equal Failure: Values are not within 9 decimal places` / `Expected: 2 (rounded from 2)` / `Actual: 4 (rounded from 4)` | muerde |
| 4 | FuzzSolarSystemTests | FuzzSolarSystemTests.UnCicloDeJerarquia_SeRechaza | `SolarSystemLoader.cs:499-503` la guarda de ciclo | el `throw new SolarSystemException(...)` de la jerarquía → `break;` | FALLO en `FuzzSolarSystemTests.cs:379` | `Assert.Throws Failure: No exception was thrown` / `Expected: typeof(Ors.Core.World.SolarSystemException)` | muerde |
| 5 | FuzzSolarSystemTests | FuzzSolarSystemTests.UnSemiejeMayorNoFinito_SeRechaza | `SolarSystemLoader.cs:343` el guarda del semieje | `if (!double.IsFinite(entry.SemiMajorAxis) \|\| !(entry.SemiMajorAxis > 0))` → `if (!(entry.SemiMajorAxis > 0))` | FALLO en `FuzzSolarSystemTests.cs:412` (aserción agregada) | `Assert.Contains Failure: Sub-string not found` / `String: "El cuerpo 'Rock' no tiene una orbita vali"···` / `Not found: "semieje mayor"` | muerde (nació verde: cerró con aserción) |
| 6 | FuzzSolarSystemTests | FuzzSolarSystemTests.UnaMagnitudDelCuerpoNoFinita_SeRechaza | `SolarSystemLoader.cs:289` el guarda del relieve | `body.MaxTerrainHeight = RequireFinite(subject, "MaxTerrainHeight", entry.MaxTerrainHeight);` → `body.MaxTerrainHeight = entry.MaxTerrainHeight;` | FALLO en `FuzzSolarSystemTests.cs:432` | `Assert.Throws Failure: No exception was thrown` / `Expected: typeof(Ors.Core.World.SolarSystemException)` | muerde |
| 7 | FuzzSolarSystemTests | FuzzSolarSystemTests.UnaAtmosferaNoFinita_SeRechaza | `SolarSystemLoader.cs:307` el guarda de la altura de atmósfera | `Height = RequireFinite(subject, "Atmosphere.Height", entry.Atmosphere.Height),` → `Height = entry.Atmosphere.Height,` | FALLO en `FuzzSolarSystemTests.cs:452` | `Assert.Throws Failure: No exception was thrown` / `Expected: typeof(Ors.Core.World.SolarSystemException)` | muerde |
| 8 | FuzzStructureTests | FuzzStructureTests.CampanaDeRejillas_ProduceEstructurasCoherentes | `PartStructure.cs:157` el informe de desconectadas | `if (visited.Count != bounds.Count)` → `if (visited.Count != bounds.Count && bounds.Count < 0)` | FALLO en `FuzzStructureTests.cs:185` | `PartStructure.Validate: 4 caso(s) fuera del contrato (semilla 20261201, 100 casos).` / `flotante: 1 problema(s); muestra: flotante: el componente conexo del mando tiene 1 pieza(s) y la nave 2` | muerde |
| 9 | FuzzStructureTests | FuzzStructureTests.UnPlanoApilado_SeSigueValidandoIgualQueAntes | `PartStructure.cs:39` el contacto de arista | `Touches(GridRect other, double epsilon = 1e-6)` → `= -1.0)` | FALLO en `FuzzStructureTests.cs:293` | `2 pieza(s) no estan unidas al resto de la nave.` | muerde |
| 10 | ClavesUsadasEnElJuegoTests | ClavesUsadasEnElJuegoTests.LasClavesQueUsaElJuego_ExistenEnLasDosTablas | `Localization.cs:69` la fila `app.title` de la tabla española | se borra la fila `["app.title"] = "ORBITAL ROCKET SIMULATOR",` de la tabla española (`:69`); la inglesa (`:480`) queda | FALLO en `ClavesUsadasEnElJuegoTests.cs:100` | `el juego usa claves que no estan en las dos tablas: app.title` | muerde |
| 11 | ClavesUsadasEnElJuegoTests | ClavesUsadasEnElJuegoTests.LosMotivosDelAborto_TienenSuClaveYUnSoloDueno | `AbortRules.cs:288` el motivo `NoCapsule` | se borra la rama `AbortRejection.NoCapsule => "hud.telemetry.tower.reason.noCapsule",` (cae en `_ => string.Empty`) | FALLO en `ClavesUsadasEnElJuegoTests.cs:170` | `motivos de aborto sin clave en las dos tablas: NoCapsule -> ''` | muerde |
| 12 | PropertyActivationZoneTests | PropertyActivationZoneTests.MatrizEstadoAccion_CadaEstadoOfreceSoloLaAccionDeSuFila | `ActivationZone.cs:237` la zona del motor | `else if (part.IsEngine && !part.EngineOn)` → `else if (part.IsEngine)` | FALLO en `PropertyActivationZoneTests.cs:311` | `Assert.Equal Failure: Collections differ` / `Expected: []` / `Actual: [ToggleEngine]` | muerde |
| 13 | PropertyActivationZoneTests | PropertyActivationZoneTests.MatrizEstadoAccion_CadaEstadoOfreceSoloLaAccionDeSuFila | `ActivationZone.cs:334` el servicio que ofrece la base | `return BaseRules.HasDamagedParts(client.Vessel)` → `return client.Vessel.Parts.Count < 0` | FALLO en `PropertyActivationZoneTests.cs:311` | `Expected: [RepairFromBase]` / `Actual: [RefuelFromBase]` | muerde |
| 14 | PropertyActivationZoneTests | PropertyActivationZoneTests.DespuesDeCadaAccion_LaZonaQueQuedaEsLaDeLaTabla | `ActivationZone.cs:587` el suelte del anclaje | se borra `BaseRules.Release(simulator.Vessel);` de `TryReleaseBase` | FALLO en `PropertyActivationZoneTests.cs:410` | `Assert.Equal Failure: Values differ` / `Expected: AnchorBase` / `Actual: ReleaseBase` | muerde |
| 15 | PropertyActivationZoneTests | PropertyActivationZoneTests.MatrizEstadoAccion_CadaEstadoOfreceSoloLaAccionDeSuFila | `PropertyActivationZoneTests.cs:98` (oráculo) la acción de la fila del paracaídas | `ActivationAction.DeployParachute,` → `ActivationAction.ToggleEngine,` en la primera celda de `Matriz` | FALLO en `PropertyActivationZoneTests.cs:311` | `Assert.Equal Failure: Collections differ` / `Expected: [ToggleEngine]` / `Actual: [DeployParachute]` | muerde |
| 16 | PropertyActivationZoneTests | PropertyActivationZoneTests.MatrizEstadoAccion_DevuelveElResultadoDeSuFilaYElRechazoNoMutaNada | `PropertyActivationZoneTests.cs:834` (oráculo) el motivo esperado | `return motivo.Replace("{parte}", part).Replace("{tapa}", lid);` → `return motivo.Replace("{parte}", "{parte}").Replace("{tapa}", "{tapa}");` | FALLO en `PropertyActivationZoneTests.cs:356` | `Assert.Equal Failure: Strings differ` / `Expected: "la pieza {parte} no tiene una acción disp"···` / `Actual: "la pieza Paracaídas 2×1#2 no tiene una ac"···` | muerde |
| 17 | PropertyCollisionTests | PropertyCollisionTests.ChoqueInelastico_ConservaElMomentoYLaRestitucionValeCero | `VesselCollision.cs:137` el impulso sobre la primera nave | `bodyA.Velocity -= normal * (impulse * inverseMassA);` → `bodyA.Velocity +=...` | FALLO en `PropertyCollisionTests.cs:203` | `la primera nave quedo en (8,945, -4,208) y la ley inelastica pide (-4,873, -4,208) en la muestra 0 eje=X m1=7,363 m2=7,639 u1=2,036 u2=11,532 separacion=0,846` | muerde |
| 18 | PropertyCollisionTests | PropertyCollisionTests.ContactoQueSeSepara_NoAplicaImpulsoYDejaLasVelocidadesIntactas | `VesselCollision.cs:134` la guarda de separación | `if (relativeNormalSpeed < 0.0)` → `if (relativeNormalSpeed != 0.0)` | FALLO en `PropertyCollisionTests.cs:263` | `Assert.Equal Failure: Values differ` / `Expected: (-5,496, 0)` / `Actual: (-2,64, 0)` | muerde |
| 19 | PropertyCollisionTests | PropertyCollisionTests.ChoqueInelastico_ConservaElMomentoYLaRestitucionValeCero | `PropertyCollisionTests.cs:110` (oráculo) la masa total del choque | `double total = firstMass + secondMass;` → `double total = firstMass;` | FALLO en `PropertyCollisionTests.cs:203` | `la primera nave quedo en (-4,873, -4,208) y la ley inelastica pide (-9,928, -4,208) en la muestra 0 eje=X m1=7,363 m2=7,639 u1=2,036 u2=11,532 separacion=0,846` | muerde |
| 20 | PropertyCareerFundsTests | PropertyCareerFundsTests.ComprasYPremios_ConservanLosCreditosYElSaldoNuncaEsNegativo | `CareerRules.cs:236` el contador de misiones del premio | se borra `career.CountMission;` de `Award` | FALLO en `PropertyCareerFundsTests.cs:153` | `Assert.Equal Failure: Values differ` / `Expected: 1` / `Actual: 0` | muerde |
| 21 | PropertyCareerFundsTests | PropertyCareerFundsTests.ElPrecioExactoAlcanzaYUnCreditoMenosSeRechazaSinTocarNada | `CareerRules.cs:166` el borde del saldo | `if (!career.TrySpend(price))` → `if (!(career.Funds > price) \|\| !career.TrySpend(price))` | FALLO en `PropertyCareerFundsTests.cs:228` | `fondos insuficientes para 'engine_hawk': cuesta 435 y hay 435` | muerde |
| 22 | PropertyCareerFundsTests | PropertyCareerFundsTests.ComprasYPremios_ConservanLosCreditosYElSaldoNuncaEsNegativo | `PropertyCareerFundsTests.cs:79` (oráculo) la base de precio de motor | `PartCategory.Engine => 400,` → `PartCategory.Engine => 450,` en `BasePrice` | FALLO en `PropertyCareerFundsTests.cs:195` | `el saldo quedo en 761,966023 y la conservacion pide 711,966023 (inicial 1200 + premios 81,966023 - gastos 570,000000) en la muestra 3 saldo=1281,97 esperado=1281,97` | muerde |

## La aserción que cerró el único hueco

`UnSemiejeMayorNoFinito_SeRechaza` sólo afirmaba el **tipo** de la excepción. Al
apagar el guarda del semieje (`SolarSystemLoader.cs:343`), el lector no acepta el
infinito: cae en `ConicOrbit.FromElements`, que lanza `InvalidOperationException`,
y `FromElements` la traduce a `SolarSystemException` en `:388-393`. La prueba
seguía verde por el segundo camino. Se agregó **una** aserción, que fija el
motivo del guarda y no lee ninguna constante del producto:

`csharp
        SolarSystemException error = Assert.Throws<SolarSystemException>(
             => SolarSystemLoader.FromJson(text));

        // El motivo es la mitad que el tipo de excepción no distingue: el
        // constructor de la orbita rechaza el mismo estado con otra frase, así
        // que sin esta aserción apagar el guarda del semieje mayor deja la
        // prueba en verde por el segundo camino.
        Assert.Contains("semieje mayor", error.Message, System.StringComparison.Ordinal);
`

Con la aserción puesta la fila 5 cae, y sin mutar el conteo de pruebas sigue en
**1174**. La suite no cambió de tamaño: no se agregó ningún caso.

## Lo que no muere, y por qué no es un diente

La mutación de la fila 13 **no** cae contra
`DespuesDeCadaAccion_LaZonaQueQuedaEsLaDeLaTabla`, y no es equivalente: es un
**diente corto de esa prueba**. La fila «base con visitante dañada» de esa tabla
espera que después de la acción quede la zona `RefuelFromBase`, y eso es
exactamente lo que ocurre cuando la base ofrece el servicio equivocado
(reabastecer en lugar de reparar): la acción se ejecuta, la visitante sigue sana
y la zona siguiente es la misma. La prueba no distingue cuál de los dos servicios
se ejecutó; `MatrizEstadoAccion_CadaEstadoOfreceSoloLaAccionDeSuFila` sí lo
distingue (fila 13, `Expected: [RepairFromBase]` / `Actual: [RefuelFromBase]`).
No se agregó ninguna aserción a la prueba corta: el servicio está vigilado por la
otra mitad de la matriz, que es donde el oráculo declara la acción.

## Recuento al cerrar

| veredicto | mutaciones | filas |
|---|---:|---:|
| detectadas (al menos un rojo observado) | 22 | 22 |
| supervivientes | 0 | 0 |
| equivalentes justificadas | 0 | 0 |
| inválidas (no compilan o rompen el arnés) | 0 | 0 |
| **total** | **22** | **22** |

De las 22 filas, **4 son del oráculo** (15, 16, 19 y 22) y las cuatro caen: ninguna
de estas propiedades estaba verde por casualidad. Las **18 pruebas** de las seis
suites quedan con al menos una fila.

## `src/`, `game/` y `tools/` idénticos

El agregado es el SHA-256 de la lista ordenada de `ruta relativa + " " + hash`,
unida por salto de línea en UTF-8. Para `src/` y `game/` se toman los `.cs` fuentes
(sin `bin/`, `obj/` ni `.godot/`); para `tools/`, los `.ps1`.

`text
src   109 archivos.cs  agregado antes:  CC5BBE1168C61660D9CCE60EADA55FD1726D0FA2CC4FCA78D2974A12C133F3E3
src   109 archivos.cs  agregado al cerrar: CC5BBE1168C61660D9CCE60EADA55FD1726D0FA2CC4FCA78D2974A12C133F3E3
game   37 archivos.cs  agregado antes:  CF403A5FAB34C61BD135995C2FD04E57F01CA9F040F5E6441FBC5E504C91AF70
game   37 archivos.cs  agregado al cerrar: CF403A5FAB34C61BD135995C2FD04E57F01CA9F040F5E6441FBC5E504C91AF70
tools   6 archivos.ps1 agregado antes:  46F63374388BCB03B4214FC83590A346DA3437283468EE9C301CA425E8AD2516
tools   6 archivos.ps1 agregado al cerrar: 46F63374388BCB03B4214FC83590A346DA3437283468EE9C301CA425E8AD2516
Ors.Core.dll SHA-256 antes:   CB491D59BDAB3C2B656B31F1C4FF8039B5C7FF9E3896FA5E5DA3985C08C2A7EF
Ors.Core.dll SHA-256 después: CB491D59BDAB3C2B656B31F1C4FF8039B5C7FF9E3896FA5E5DA3985C08C2A7EF
`

La DLL vuelve al hash de la línea base después de restaurar y compilar con
`-t:Rebuild`; no se usó la fecha como prueba. `game/` y `tools/` no se tocaron en
esta unidad: las tres guardas de `ClavesUsadasEnElJuegoTests` leen `game/Scripts`
sin modificarlo.

## Cierre

`text
dotnet test <repo>-worktrees\ors-dientes-155\tests\Ors.Core.Tests\Ors.Core.Tests.csproj   (al cerrar)
  Correctas! - Con error:     0, Superado:  1174, Omitido:     0, Total:  1174, Duración: 2 s - Ors.Core.Tests.dll (net8.0)
`

`text
pwsh tools/cobertura-mutacion.ps1   (al cerrar)
== Informes leidos: 66
   tablas de auditoria: 71
   tablas de escena (banderas fuera del runner, no cuentan): 7 en 7 informes
   tablas ignoradas (no son de auditoria): 59
   suites con auditoria: 155 / 155
   suites sin auditoria: 0
   pruebas auditadas: 470 de 1174 (40,0 %)
   veredictos (filas): muerde 756 | diente corto 8 | no muerde 23 | sin clasificar 10
   filas de hueco: 41  ->  abiertas 0 | cerradas despues 41
   abiertas por veredicto: diente corto 0 | no muerde 0 | sin clasificar 0
== Huecos abiertos (0)
   470 auditadas + 704 en suites auditadas sin auditar + 0 en suites sin auditar = 1174   [OK]
== Suites sin auditoria (0), orden alfabetico
== Filas no resueltas: 13
`

La suma de control cierra: **470 auditadas + 704 en suites auditadas sin auditar +
0 en suites sin auditar = 1174**, que es la fila de `--list-tests`. Las 18 pruebas
nuevas son exactamente las que separan las 452 auditadas de antes de las 470 de
hoy. Las **13 filas no resueltas** son las mismas de antes de este informe: las 22
filas de la tabla de arriba se resuelven todas (el script no agrega ninguna fila
nueva a esa lista). La tabla de inventario y la de recuento son las dos tablas
nuevas que no son de auditoría, y dejan `tablas ignoradas` en 59: dos más que las
57 de antes.

## Key Learnings

- Una prueba de campaña de fuzz se audita por la excepción que **no** debe salir:
  cambiar el `catch` del lector de JSON por otro tipo deja 47 de 100 casos fuera
  del contrato, y sin eso el verde no dice que la campaña mire el tipo.
- Un guarda de finitud apagado no tumba el sistema que lo usa: el constructor de
  la órbita rechaza el mismo estado y el lector traduce la excepción al mismo
  tipo. La aserción sobre el motivo, no sobre el tipo, es la que cierra ese hueco.
- La tabla de la zona de activación después de la acción no distingue cuál de los
  dos servicios de la base se ejecutó, porque los dos convergen en la misma zona;
  la mitad que declara la acción es la que mide esa rama.
