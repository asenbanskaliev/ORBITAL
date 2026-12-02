# Pruebas dientes de los eventos de vuelo: diseno y partida

Item 522. `TelemetryEventTests` (17 casos) nacio en el item 517 y quedo sin fila
de auditoria en `tools/cobertura-mutacion.ps1`: la cifra de suites con auditoria
estaba en **125 de 126**. Con este informe la suite entra al indice y la cifra
pasa a **126 de 126**. La suite cambia **una** asercion del 517 (la cuenta del
tope pasa a fijar cual renglon sobrevive) y suma **tres** en
`UnaOrbitaQueTocaLaAtmosfera_NoCuentaComoAlcanzada` (el estado sin conica, la
conica abierta y la ausencia de linea); **no agrega casos**: sigue con 17 casos y
la suite completa sigue en **1049**.

Metodo por fila: (1) una edicion en `src/Ors.Core/Telemetry/TelemetryRecorder.cs`,
`src/Ors.Core/Text/Localization.cs` o `src/Ors.Core/Physics/FlightSimulator.cs`;
(2) `dotnet build <repo>-worktrees\ors-filas-eventos\tests\Ors.Core.Tests\Ors.Core.Tests.csproj
-t:Rebuild` (ruta **absoluta**) y `dotnet test <csproj> --no-build --filter
"FullyQualifiedName~TelemetryEventTests"`; (3) restauracion por copia byte a byte
del archivo leido antes de mutar y comparacion de SHA-256. **33 mutaciones
distintas, 46 corridas y 49 restauraciones con SHA-256 identico.**

**Se descarto una primera version de la asercion de la conica abierta.** El
estado hiperbolico se observaba dos veces seguidas y la mutacion de `:170` daba
`Correctas! - Con error: 0, Superado: 17`: la primera observacion solo siembra,
pero igual escribe `_inOrbit = inOrbit` (`:143`), asi que el segundo `Track` ya
no ve una transicion. La asercion final siembra un estado **sin** conica
(`Suborbital`, `CurrentOrbit` nulo) y recien despues pasa al estado hiperbolico
con `RestoreState`; ahi la mutacion cae. La mutacion de prueba se reenvio y
quedo en rojo: es la fila 14.

## Inventario de ramas

`metodo` es el rango del metodo en el archivo de prueba final (`lineas`) y `rama`
es el codigo del nucleo que ese metodo mira.

| grupo | metodo | lineas (archivo:linea) | rama vigilada |
|---|---|---|---|
| TelemetryEventTests | `ElAterrizaje_DejaUnaLineaYNoSeRepiteMientrasElEstadoSigue` | `TelemetryEventTests.cs:144-169` | `TelemetryRecorder.cs:112` la siembra, `:114` el corte por transicion, `:116` la rama `Landed`, `:118` la hora, `:141` el modo guardado; `FlightSimulator.cs:211` el modo y `:746` `Mode = Landed` |
| TelemetryEventTests | `ElAmerizaje_TambienDejaLaLineaDeAterrizaje` | `TelemetryEventTests.cs:172-195` | `TelemetryRecorder.cs:116` la parte `Splashed`; `FlightSimulator.cs:737` `Mode = Splashed` |
| TelemetryEventTests | `ElChoque_DejaUnaLineaUnaSolaVez` | `TelemetryEventTests.cs:198-222` | `TelemetryRecorder.cs:120` la rama `Destroyed` con causa `Impact`, `:122` la hora, `:114` el corte; `FlightSimulator.cs:227` `LastDestruction` y `:717-721` la rama catastrofica |
| TelemetryEventTests | `LaDestruccionPorCalor_NoSeRegistraComoChoque` | `TelemetryEventTests.cs:229-244` | `TelemetryRecorder.cs:120` la condicion de causa; `FlightSimulator.cs:673-674` `Mode = Destroyed` con `Overheat` |
| TelemetryEventTests | `LaOrbitaAlcanzada_DejaUnaLineaUnaSolaVez` | `TelemetryEventTests.cs:247-269` | `TelemetryRecorder.cs:135` la entrada en orbita, `:137` el tipo, `:143` el flag; `:166-179` `HasStableOrbit`; `FlightSimulator.cs:355` `CurrentOrbit` y `:1416` `SetOrbit` |
| TelemetryEventTests | `UnaOrbitaQueTocaLaAtmosfera_NoCuentaComoAlcanzada` | `TelemetryEventTests.cs:276-311` | `TelemetryRecorder.cs:175-176` el piso (radio + altura de atmosfera), `:178` periapsis sobre el piso, `:170` la conica cerrada |
| TelemetryEventTests | `ElReingreso_DejaUnaLineaAlCruzarElBordeDeLaAtmosfera` | `TelemetryEventTests.cs:314-345` | `TelemetryRecorder.cs:130` el cruce con `!_insideAtmosphere`, `:132` el tipo, `:142` el flag; `CelestialBody.cs:221-222` `IsInsideAtmosphere` (`<` estricto) |
| TelemetryEventTests | `ElAcople_DejaUnaLineaConElNombreDeLaNaveInvitada` | `TelemetryEventTests.cs:348-360` | `TelemetryRecorder.cs:151-159` `RecordDock`: `:156` la hora, `:157` el tipo y `:158` el nombre |
| TelemetryEventTests | `LaBitacora_PublicaLosEventosDelMasViejoAlMasNuevo` | `TelemetryEventTests.cs:363-384` | `TelemetryRecorder.cs:300-323` `LogEvents`: `:302` la guarda del tope, `:307` el tope, `:315` el desplazamiento al extremo nuevo, `:317-320` la copia |
| TelemetryEventTests | `Limpiar_BorraLosEventosYVuelveASembrarElEstado` | `TelemetryEventTests.cs:387-405` | `TelemetryRecorder.cs:225-235` `Clear`: `:228` la lista de eventos, `:232` la siembra, `:233-234` los dos flags |
| TelemetryEventTests | `CadaTipoDeEvento_TieneSuTextoEnLosDosIdiomasSinAcentos` | `TelemetryEventTests.cs:413-435` | `FlightEvent.cs:21-33` los cinco nombres del enum; `Localization.cs:304-308` y `:635-639` las cinco claves |
| TelemetryEventTests | `LaLineaYElEncabezadoDeEventos_SalenDeLaTablaEnLosDosIdiomas` | `TelemetryEventTests.cs:442-465` | `Localization.cs:302-303` y `:633-634` la linea del evento y el encabezado |
| TelemetryEventTests | `ElPanelDeBitacora_TomaLaRedaccionDeLosEventosDeLaTabla` | `TelemetryEventTests.cs:474-486` | `game/Scripts/Hud.Log.cs:73-87` la clave por tipo y `:121` el encabezado; la prueba lee la fuente en tiempo de corrida |

## Tabla

`rama` es la rama del nucleo que la prueba mira; `corrida` cita la linea de la
asercion que fallo, con el archivo de prueba final (17 casos en la suite). Las
citas de `rojo observado` van separadas por `/` y recortadas con `···` donde la
salida repite la misma entrada.

| # | suite | prueba | rama | mutación | corrida | rojo observado | veredicto |
|---|---|---|---|---|---|---|---|
| 1 | TelemetryEventTests | TelemetryEventTests.ElAterrizaje_DejaUnaLineaYNoSeRepiteMientrasElEstadoSigue | `TelemetryRecorder.cs:114` el corte por transicion | `:114` `if (mode != previous)` → `if (true)` | FALLO en `TelemetryEventTests.cs:168` | `Assert.Single Failure: The collection contained 6 items` / `Collection: [FlightEvent { Time = 0,44999999999999996, Kind = Landed, Detail =  }, ···]` / `Con error: 2, Superado: 15` | muerde |
| 2 | TelemetryEventTests | TelemetryEventTests.ElAterrizaje_DejaUnaLineaYNoSeRepiteMientrasElEstadoSigue | `TelemetryRecorder.cs:116` la rama `Landed` | `:116` `if (mode is FlightMode.Landed or FlightMode.Splashed)` → `if (mode is FlightMode.Splashed)` | FALLO en `TelemetryEventTests.cs:158` | `Assert.Single Failure: The collection was empty` / `Con error: 2, Superado: 15` | muerde |
| 3 | TelemetryEventTests | TelemetryEventTests.ElAterrizaje_DejaUnaLineaYNoSeRepiteMientrasElEstadoSigue | `TelemetryRecorder.cs:142` el flag de la atmosfera | `:142` `_insideAtmosphere = insideAtmosphere;` → `_insideAtmosphere = false;` | FALLO en `TelemetryEventTests.cs:158` | `Assert.Single Failure: The collection contained 2 items` / `Collection: [FlightEvent { Time = 0,44999999999999996, Kind = Landed, Detail =  }, FlightEvent { Time = 0,44999999999999996, Kind = Reentry, Detail =  }]` / `Con error: 5, Superado: 12` | muerde |
| 4 | TelemetryEventTests | TelemetryEventTests.ElAmerizaje_TambienDejaLaLineaDeAterrizaje | `TelemetryRecorder.cs:116` la parte `Splashed` | `:116` `if (mode is FlightMode.Landed or FlightMode.Splashed)` → `if (mode is FlightMode.Landed)` | FALLO en `TelemetryEventTests.cs:193` | `Assert.Single Failure: The collection was empty` / `Con error: 1, Superado: 16` | muerde |
| 5 | TelemetryEventTests | TelemetryEventTests.ElChoque_DejaUnaLineaUnaSolaVez | `TelemetryRecorder.cs:114` el corte por transicion | `:114` `if (mode != previous)` → `if (true)` | FALLO en `TelemetryEventTests.cs:221` | `Assert.Single Failure: The collection contained 6 items` / `Collection: [FlightEvent { Time = 6,549999999999985, Kind = Crashed, Detail =  }, ···]` / `Con error: 2, Superado: 15` | muerde |
| 6 | TelemetryEventTests | TelemetryEventTests.ElChoque_DejaUnaLineaUnaSolaVez | `TelemetryRecorder.cs:120` la rama `Destroyed` con causa `Impact` | `:120` `... && simulator.LastDestruction is DestructionCause.Impact` → `... is DestructionCause.Overheat` | FALLO en `TelemetryEventTests.cs:213` | `Assert.Single Failure: The collection was empty` / `Con error: 2, Superado: 15` | muerde |
| 7 | TelemetryEventTests | TelemetryEventTests.ElChoque_DejaUnaLineaUnaSolaVez | `FlightSimulator.cs:720` y `:728` la causa de impacto | `:720` y `:728` `LastDestruction = DestructionCause.Impact;` → `= DestructionCause.Overheat;` (dos) | FALLO en `TelemetryEventTests.cs:209` | `Assert.Equal Failure: Values differ` / `Expected: Impact` / `Actual:   Overheat` / `Con error: 1, Superado: 16` | muerde |
| 8 | TelemetryEventTests | TelemetryEventTests.LaDestruccionPorCalor_NoSeRegistraComoChoque | `TelemetryRecorder.cs:120` la condicion de causa | `:120` `mode is FlightMode.Destroyed && simulator.LastDestruction is DestructionCause.Impact` → `mode is FlightMode.Destroyed` | FALLO en `TelemetryEventTests.cs:243` | `Assert.DoesNotContain Failure: Filter matched in collection` / `Collection: [FlightEvent { Time = 38,249999999999964, Kind = Crashed, Detail =  }]` / `Con error: 1, Superado: 16` | muerde |
| 9 | TelemetryEventTests | TelemetryEventTests.LaDestruccionPorCalor_NoSeRegistraComoChoque | `FlightSimulator.cs:674` la causa de la destruccion por calor | `:674` `LastDestruction = DestructionCause.Overheat;` → `= DestructionCause.Impact;` | FALLO en `TelemetryEventTests.cs:243` | `Assert.DoesNotContain Failure: Filter matched in collection` / `Collection: [FlightEvent { Time = 38,249999999999964, Kind = Crashed, Detail =  }]` / `Con error: 1, Superado: 16` | muerde |
| 10 | TelemetryEventTests | TelemetryEventTests.LaDestruccionPorCalor_NoSeRegistraComoChoque | `TelemetryRecorder.cs:120` la causa pedida, en la otra direccion | `:120` `... is DestructionCause.Impact` → `... is DestructionCause.Overheat` | FALLO en `TelemetryEventTests.cs:243` | `Assert.DoesNotContain Failure: Filter matched in collection` / `Collection: [FlightEvent { Time = 38,249999999999964, Kind = Crashed, Detail =  }]` / `Con error: 2, Superado: 15` | muerde |
| 11 | TelemetryEventTests | TelemetryEventTests.LaOrbitaAlcanzada_DejaUnaLineaUnaSolaVez | `TelemetryRecorder.cs:137` el tipo del evento de orbita | `:137` `new FlightEvent(simulator.Time, FlightEventKind.Orbit, string.Empty)` → `... FlightEventKind.Reentry,...` | FALLO en `TelemetryEventTests.cs:260` | `Assert.Equal Failure: Values differ` / `Expected: Orbit` / `Actual:   Reentry` / `Con error: 1, Superado: 16` | muerde |
| 12 | TelemetryEventTests | TelemetryEventTests.LaOrbitaAlcanzada_DejaUnaLineaUnaSolaVez | `TelemetryRecorder.cs:143` el flag de la orbita | `:143` `_inOrbit = inOrbit;` → `_inOrbit = false;` | FALLO en `TelemetryEventTests.cs:267` | `Assert.Single Failure: The collection contained 6 items` / `Collection: [FlightEvent { Time = 0, Kind = Orbit, Detail =  }, ···]` / `Con error: 1, Superado: 16` | muerde |
| 13 | TelemetryEventTests | TelemetryEventTests.UnaOrbitaQueTocaLaAtmosfera_NoCuentaComoAlcanzada | `TelemetryRecorder.cs:175-176` el piso de la orbita estable | `:176` `(simulator.CurrentBody.Atmosphere?.Height ?? 0.0)` → `0.0` | FALLO en `TelemetryEventTests.cs:286` | `Assert.DoesNotContain Failure: Filter matched in collection` / `Collection: [FlightEvent { Time = 0, Kind = Reentry, Detail =  }, FlightEvent { Time = 0, Kind = Orbit, Detail =  }]` / `Con error: 1, Superado: 16` | muerde |
| 14 | TelemetryEventTests | TelemetryEventTests.UnaOrbitaQueTocaLaAtmosfera_NoCuentaComoAlcanzada | `TelemetryRecorder.cs:170` la conica cerrada | `:170` `if (orbit is null \|\| !orbit.IsClosed)` → `if (orbit is null)` | FALLO en `TelemetryEventTests.cs:310` | `Assert.DoesNotContain Failure: Filter matched in collection` / `Collection: [FlightEvent { Time = 0, Kind = Orbit, Detail =  }]` / `Con error: 1, Superado: 16` | muerde |
| 15 | TelemetryEventTests | TelemetryEventTests.ElReingreso_DejaUnaLineaAlCruzarElBordeDeLaAtmosfera | `TelemetryRecorder.cs:130` el cruce del borde | `:130` `if (insideAtmosphere && !_insideAtmosphere)` → `if (insideAtmosphere && _insideAtmosphere)` | FALLO en `TelemetryEventTests.cs:336` | `Assert.Single Failure: The collection was empty` / `Con error: 5, Superado: 12` | muerde |
| 16 | TelemetryEventTests | TelemetryEventTests.ElReingreso_DejaUnaLineaAlCruzarElBordeDeLaAtmosfera | `TelemetryRecorder.cs:142` el flag de la atmosfera | `:142` `_insideAtmosphere = insideAtmosphere;` → `_insideAtmosphere = false;` | FALLO en `TelemetryEventTests.cs:344` | `Assert.Single Failure: The collection contained 6 items` / `Collection: [FlightEvent { Time = 200,00000000001123, Kind = Reentry, Detail =  }, ···]` / `Con error: 5, Superado: 12` | muerde |
| 17 | TelemetryEventTests | TelemetryEventTests.ElAcople_DejaUnaLineaConElNombreDeLaNaveInvitada | `TelemetryRecorder.cs:157` el tipo del acople | `:157` `FlightEventKind.Docked,` → `FlightEventKind.Landed,` | FALLO en `TelemetryEventTests.cs:357` | `Assert.Equal Failure: Values differ` / `Expected: Docked` / `Actual:   Landed` / `Con error: 1, Superado: 16` | muerde |
| 18 | TelemetryEventTests | TelemetryEventTests.ElAcople_DejaUnaLineaConElNombreDeLaNaveInvitada | `TelemetryRecorder.cs:158` el nombre de la nave invitada | `:158` `otherVesselName ?? string.Empty` → `string.Empty` | FALLO en `TelemetryEventTests.cs:358` | `Assert.Equal Failure: Strings differ` / `Expected: "Sonda"` / `Actual:   ""` / `Con error: 2, Superado: 15` (cae tambien `LaBitacora...:376`) | muerde |
| 19 | TelemetryEventTests | TelemetryEventTests.LaBitacora_PublicaLosEventosDelMasViejoAlMasNuevo | `TelemetryRecorder.cs:307` el tope | `:307` `int count = System.Math.Min(maxRows, _events.Count);` → `int count = _events.Count;` | FALLO en `TelemetryEventTests.cs:382` | `Assert.Single Failure: The collection contained 2 items` / `Collection: [FlightEvent { Time = 0, Kind = Docked, Detail = Sonda }, FlightEvent { Time = 1, Kind = Docked, Detail = Nave de servicio }]` / `Con error: 1, Superado: 16` | muerde |
| 20 | TelemetryEventTests | TelemetryEventTests.LaBitacora_PublicaLosEventosDelMasViejoAlMasNuevo | `TelemetryRecorder.cs:315` el extremo que sobrevive al tope | `:315` `int first = _events.Count - count;` → `int first = 0;` | FALLO en `TelemetryEventTests.cs:382` | `Assert.Equal Failure: Strings differ` / `Expected: "Nave de servicio"` / `Actual:   "Sonda"` / `Con error: 1, Superado: 16` | muerde |
| 21 | TelemetryEventTests | TelemetryEventTests.LaBitacora_PublicaLosEventosDelMasViejoAlMasNuevo | `TelemetryRecorder.cs:302` la guarda del tope | `:302` `if (maxRows <= 0)` → `if (false)` (las dos del archivo) | FALLO en `TelemetryEventTests.cs:383` | `Assert.Throws Failure: No exception was thrown` / `Expected: typeof(System.ArgumentOutOfRangeException)` / `Con error: 1, Superado: 16` | muerde |
| 22 | TelemetryEventTests | TelemetryEventTests.Limpiar_BorraLosEventosYVuelveASembrarElEstado | `TelemetryRecorder.cs:228` la lista de eventos de `Clear` | `:228` `_events.Clear;` → `/*_events.Clear;*/` | FALLO en `TelemetryEventTests.cs:399` | `Assert.Empty Failure: Collection was not empty` / `Collection: [FlightEvent { Time = 0,44999999999999996, Kind = Landed, Detail =  }]` / `Con error: 1, Superado: 16` | muerde |
| 23 | TelemetryEventTests | TelemetryEventTests.Limpiar_BorraLosEventosYVuelveASembrarElEstado | `TelemetryRecorder.cs:112` la siembra de la primera observacion | `:112` `if (_mode is FlightMode previous)` → `if ((_mode ?? FlightMode.Destroyed) is FlightMode previous)` | FALLO en `TelemetryEventTests.cs:395` | `Assert.Single Failure: The collection contained 2 items` / `Collection: [FlightEvent { Time = 0, Kind = Reentry, Detail =  }, FlightEvent { Time = 0,44999999999999996, Kind = Landed, Detail =  }]` / `Con error: 4, Superado: 13` | muerde |
| 24 | TelemetryEventTests | TelemetryEventTests.Limpiar_BorraLosEventosYVuelveASembrarElEstado | `TelemetryRecorder.cs:232` la siembra de `Clear` | `:232` `_mode = null;` → `/*_mode = null;*/` | FALLO en `TelemetryEventTests.cs:404` | `Assert.Empty Failure: Collection was not empty` / `Collection: [FlightEvent { Time = 0,44999999999999996, Kind = Reentry, Detail =  }]` / `Con error: 1, Superado: 16` | muerde |
| 25 | TelemetryEventTests | TelemetryEventTests.CadaTipoDeEvento_TieneSuTextoEnLosDosIdiomasSinAcentos | `Localization.cs:307` la clave que deriva del nombre del enum | `:307` `["hud.log.event.reentry"]` → `["hud.log.event.entry"]` | FALLO en `TelemetryEventTests.cs:420` | `CadaTipoDeEvento_...(kind: Reentry)` / `falta hud.log.event.reentry` / `Con error: 1, Superado: 16` | muerde |
| 26 | TelemetryEventTests | TelemetryEventTests.CadaTipoDeEvento_TieneSuTextoEnLosDosIdiomasSinAcentos | `Localization.cs:305` el texto castellano sin acentos | `:305` `["hud.log.event.crashed"] = "choque",` → `= "chóque",` | FALLO en `TelemetryEventTests.cs:428` | `CadaTipoDeEvento_...(kind: Crashed)` / `el texto castellano tiene acentos: chóque` / `Con error: 1, Superado: 16` | muerde |
| 27 | TelemetryEventTests | TelemetryEventTests.CadaTipoDeEvento_TieneSuTextoEnLosDosIdiomasSinAcentos | `Localization.cs:636` el texto ingles distinto del castellano | `:636` `["hud.log.event.crashed"] = "crash",` → `= "choque",` | FALLO en `TelemetryEventTests.cs:427` | `CadaTipoDeEvento_...(kind: Crashed)` / `Assert.NotEqual Failure: Strings are equal` / `Expected: Not "choque"` / `Con error: 1, Superado: 16` | muerde |
| 28 | TelemetryEventTests | TelemetryEventTests.LaLineaYElEncabezadoDeEventos_SalenDeLaTablaEnLosDosIdiomas | `Localization.cs:302` la clave del encabezado | `:302` `["hud.log.events"]` → `["hud.log.event.list"]` | FALLO en `TelemetryEventTests.cs:449` | `falta hud.log.events` / `Con error: 1, Superado: 16` | muerde |
| 29 | TelemetryEventTests | TelemetryEventTests.LaLineaYElEncabezadoDeEventos_SalenDeLaTablaEnLosDosIdiomas | `Localization.cs:634` la linea del evento en los dos idiomas | `:634` `["hud.log.event.line"] = "event {0} s   {1}",` → `= "evento {0} s   {1}",` | FALLO en `TelemetryEventTests.cs:456` | `Assert.NotEqual Failure: Strings are equal` / `Expected: Not "evento {0} s   {1}"` / `Con error: 1, Superado: 16` | muerde |

## Las aserciones que cerraron huecos

| # | rama | asercion agregada | por que no caia |
|---|---|---|---|
| 19-20 | `TelemetryRecorder.cs:315` el extremo que sobrevive al tope | `TelemetryEventTests.cs:382` `Assert.Equal("Nave de servicio", Assert.Single(recorder.LogEvents(1)).Detail)` | la asercion del 517 era `Assert.Single(recorder.LogEvents(1))`: contaba el renglon y no miraba cual. Con `first = 0` la lista devuelve el evento viejo y la cuenta sigue dando uno: `Con error: 0, Superado: 17` |
| 14 | `TelemetryRecorder.cs:170` la conica cerrada | `TelemetryEventTests.cs:288-310` siembra un estado sin conica y pasa al hiperbolico con `RestoreState` | ninguna prueba construia una conica abierta. El primer intento (dos `Track` sobre el estado hiperbolico) daba `Con error: 0, Superado: 17`: el sembrado escribe `_inOrbit` y no hay transicion que mirar |

## Equivalentes por dominio

Tres mutaciones dejan la suite en verde y no son huecos:

| # | rama | mutacion | verde observado | por que es equivalente |
|---|---|---|---|---|
| E1 | `TelemetryRecorder.cs:120` el `else if` del choque | `else if (mode is FlightMode.Destroyed` → `if (mode is FlightMode.Destroyed` | `Con error: 0, Superado: 17` | los modos son excluyentes: un mismo `Track` no puede estar `Landed`/`Splashed` y `Destroyed` a la vez, asi que la segunda rama no se alcanza despues de la primera |
| E2 | `TelemetryRecorder.cs:233-234` los dos flags de `Clear` | `_insideAtmosphere = false;` y `_inOrbit = false;` → comentario | `Con error: 0, Superado: 17` | la observacion que sigue a `Clear` no puede entrar al bloque de eventos (`:232` deja `_mode` nulo) y reescribe los dos flags en `:141-143` antes de que nadie los lea |
| E3 | `TelemetryRecorder.cs:270` y `:309` las salidas tempranas por lista vacia | `if (count == 0)` → `if (false)` (las dos) | `Con error: 0, Superado: 17` | sin la salida temprana se arma un arreglo de largo cero, el bucle no itera y se devuelve el mismo arreglo vacio |

## Ramas y archivos que esta unidad no muto

| # | rama o archivo | mutacion que la voltearia | que se observo | por que no se aplico |
|---|---|---|---|---|
| N1 | `TelemetryRecorder.cs:106`, `:153` y `:193` la guarda de argumento nulo | `ArgumentNullException.ThrowIfNull(simulator);` → comentario | no se ejecuto: el texto aparece **tres** veces (`Track`, `RecordDock`, `TryRecord`) y una mutacion parcial no es distinguible | ninguna de las 17 pruebas pasa `null`; la guarda no pertenece a la regla de eventos y este archivo no se toco a ciegas |
| N2 | `game/Scripts/Hud.Log.cs:73-87` la redaccion del panel | copiar `"aterrizaje"` en el panel | no se ejecuto | `game/` esta fuera de la superficie de esta unidad; el archivo lo lee `ElPanelDeBitacora_...` en tiempo de corrida, asi que la fila queda pendiente de una unidad que pueda escribir ahi |
| N3 | `TelemetryRecorder.cs:178` el borde exacto del piso | `return orbit.Periapsis > floor;` → `>=` | `Correctas! - Con error: 0, Superado: 17` | el unico valor que separa las dos formas es la periapsis **igual** al techo, que ninguna prueba construye: los dos casos estan a 20 km y a 200 km del borde |
| N4 | `TelemetryRecorder.cs:118` el `Detail` del aterrizaje | `new FlightEvent(simulator.Time, FlightEventKind.Landed, string.Empty)` → `... "x")` | `Correctas! - Con error: 0, Superado: 17` | ninguna asercion afirma que el detalle vaya vacio fuera del acople; ver "Lo que estas pruebas no cubren" |

## Lo que estas pruebas no cubren

- **El conjunto de tipos.** El `Theory` recorre los cinco tipos nombrados en
  `TelemetryEventTests.cs:408-412`; agregar un miembro a `FlightEventKind` sin
  clave de tabla deja la suite en verde. Renombrar uno rompe la compilacion
  (`error CS0117: 'FlightEventKind' no contiene una definicion para 'Docked'`,
  corrida `mE33`), asi que el acoplamiento nombre-clave se prueba por la tabla
  (fila 25), no por el enum.
- **El borde exacto** de `HasStableOrbit` (`N3`) y **el `Detail` vacio** de los
  eventos que no son acople (`N4`).
- **El panel del HUD** (`N2`): la prueba lo lee, pero mutarlo exige escribir en
  `game/`.
- **`TryRecord` como unico llamador de `Track`.** El comentario de
  `TelemetryRecorder.cs:186-189` dice que los eventos no dependen del muestreo,
  pero esta suite llama `Track` a mano; el corte por intervalo lo vigila
  `TelemetryTests.cs:43-56`.

## Evidencia literal

Linea base antes de tocar nada, y cierre:

`text
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj   (antes)
  Correctas! - Con error:     0, Superado:  1049, Omitido:     0, Total:  1049
pwsh tools/cobertura-mutacion.ps1   (antes)
     suites con auditoria: 125 / 126
     suites sin auditoria: 1
       1. TelemetryEventTests (17)
`

`text
dotnet build Ors.slnx -t:Rebuild   (al cerrar)
    1 Advertencia(s)
    0 Errores
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --no-build
  Correctas! - Con error:     0, Superado:  1049, Omitido:     0, Total:  1049, Duración: 1 s - Ors.Core.Tests.dll (net8.0)
pwsh tools/cobertura-mutacion.ps1   (al cerrar)
== Informes leidos: 61
   tablas de auditoria: 65
   tablas ignoradas (no son de auditoria): 42
   suites con auditoria: 126 / 126
   suites sin auditoria: 0
   pruebas auditadas: 375 de 1049 (35,7 %)
   veredictos (filas): muerde 581 | diente corto 8 | no muerde 23 | sin clasificar 10
   filas de hueco: 41  ->  abiertas 0 | cerradas despues 41
   abiertas por veredicto: diente corto 0 | no muerde 0 | sin clasificar 0
== Huecos abiertos (0)
   375 auditadas + 674 en suites auditadas sin auditar + 0 en suites sin auditar = 1049   [OK]
== Suites sin auditoria (0), orden alfabetico
== Filas no resueltas: 13
== Filas sin prueba concreta (no cuentan): 36
`

Las cuatro tablas de este informe que no son de auditoria (inventario, aserciones
agregadas, equivalentes y ramas no mutadas) quedan en `tablas ignoradas`: 42 en
total, cuatro mas que las 38 del informe de las teclas fijas. Las **13 filas no
resueltas** y las **36 filas sin prueba concreta** son las mismas de antes
(`PRUEBAS-DIENTES-ANILLO.md:44`, `PRUEBAS-DIENTES-BANDA.md:33`), ninguna de este
archivo.

Las 46 corridas de la suite filtrada dejaron 40 en rojo y 6 en verde (las tres
equivalentes, `N3`, `N4` y el primer intento de la conica abierta). Cada
aplicacion se revirtio copiando el archivo leido antes de mutar: **49
restauraciones, 49 SHA-256 identicos al de linea base.**

## `src/` identico

`text
src, 104 archivos.cs, SHA-256 agregado antes de la primera mutacion: 41E85E74F5E1FFDBE982E471DBFAB7ED2A19344B5C5125401BD847D5F4E618A5
src, 104 archivos.cs, SHA-256 agregado al cerrar:                    41E85E74F5E1FFDBE982E471DBFAB7ED2A19344B5C5125401BD847D5F4E618A5
TelemetryRecorder.cs antes y despues:                                 6E1584D0F3444B8BAE77637525581958053E876F5787685416E5358E6C27862F
FlightSimulator.cs antes y despues:                                   1F43A981719FF8D8193FBBAC060E1C9E91556418782E71C77B9CFC0B4392800E
Localization.cs antes y despues:                                      3642CBDB9504DC04A85EE935C6BC133A322200345AC9696A37F11E4145B80F78
FlightEvent.cs antes y despues:                                       3B1E89F7EAC55B61F4BDBD624F052743851FD4DC97E9B2AB8C268EEBD21277FE
Ors.Core.dll tras -t:Rebuild con la suite en 1049:                    E8EBFF5E415AB8E601F73994398B534D92EFB8420827557513B5EA0CA198E876
`

El agregado es el SHA-256 de la concatenacion, en orden de ruta, de los SHA-256
en hexadecimal de cada `.cs` de `src/` (sin `bin/` ni `obj/`).

## Key Learnings

- Una asercion sobre un estado que solo se **siembra** no mide la rama: `Track`
  escribe los flags aunque no agregue linea, asi que la transicion exige una
  observacion previa con otro estado. La conica abierta necesito `RestoreState`
  para existir como transicion.
- El tope de una lista se fija con la **identidad** del renglon que sobrevive,
  no con la cuenta: `Assert.Single(LogEvents(1))` deja pasar `first = 0`.
- La causa de la destruccion se prueba desde los dos lados: mutar
  `FlightSimulator.cs:674` (el simulador miente) y mutar `:120` (la bitacora no
  pregunta) caen en la misma asercion y cubren el acoplamiento entero.
