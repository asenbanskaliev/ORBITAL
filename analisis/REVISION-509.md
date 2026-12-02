# Revision independiente de la tanda 499-507 (item 509, ciclo C11)

Revision de contexto fresco sobre `ors-revision-batch6`. No se ejecuto ningun comando
(`dotnet`, Godot, `git`): cada veredicto sale de lectura, con linea. Alcance: lo que cambio
despues de `REVISION-501.md` - 499, 500, 502, 503, 506, 507 - y el estado del 498.

## Recuento por gravedad

| gravedad | cantidad |
|---|---:|
| `defecto` | 0 |
| `deuda` | 9 |
| `correcto` | 11 |
| **total** | **20** |

## Hallazgos, ordenados por lo que pierde el jugador

| # | gravedad | archivo:linea | hallazgo | unidad propuesta |
|---|---|---|---|---|
| 1 | `deuda` (pre-existente) | `FleetSave.cs:229`; `SaveGame.cs:41-53`, `:1003-1008`; `Main.cs:173`, `:397-398` | **Una partida v1 abierta por la puerta de flota pierde todo el combustible.** `Restore` reescribe cada nave con `SaveGameService.ToJson`, y `PartSave.LegacyFuel` (`:49-53`) solo tiene setter, asi que el escalar `Fuel` no se emite; el relector ve `Resources` nulo y toma `saved.Fuel`, que ya vale 0 (`:1003-1008`). El piso del rango sigue en 1 porque "una v1, una v2 y una v3 son legitimas y ninguna pierde nada al abrirse" (`:450-453`): por esta puerta, una v1 si pierde. `FleetCompatibilityTests.cs:32-40` no escribe el escalar, asi que no lo ve. No lo causo la tanda; lo destapa la justificacion nueva del 502. | `fix(flota): la carga por flota conserva el combustible de una v1` |
| 2 | `deuda` | `analisis/PRUEBAS-DIENTES-ESCALA-PERSISTIDA.md:99-102`, `:40`, `:78`, `:49-72`; `analisis/cambios/507-cifra-no-finita.md:10` | **Las filas del 500 apuntan a lineas que ya no contienen el codigo.** El 507 inserto ocho casos y el 502 dos campos, asi que `ScaledNumbers.cs:81/83/86/88` son hoy `:86/:88/:91/:93` (`ScaledNumbers.cs:84-97`), `SaveGame.cs:626/634/635/963/966/969` son `:642/:650/:651/:979/:982/:985`, `VesselDesignStore.cs:47/56/57/117-121/124` son `:60/:69/:70/:130-134/:137`, y `EscalaPersistidaTests.cs:285-313` es hoy el caso del desbordamiento (el de una sola cifra vive en `:372-399`). Ademas `:99-102` afirma que las versiones siguen en 1 y 3 y que no hay lector viejo que descarte los campos, que es justo lo que el 502 refuta. | `docs(escala): las filas de mutacion siguen al codigo que cambio` |
| 3 | `deuda` | `Main.cs:3164-3172` frente a `SelfTest.Hud.cs:633-669` | **La escena del 506 exige una entrada por rol, no que la entrada haga lo suyo.** Intercambiar `HandleViewKey` y `HandleAudioKey` en `FixedDispatch` deja verdes `despacho=`, `despacho_mapa`, `despacho_sistema`, `despacho_audio` y `viejo_libre`: la prueba aprieta `ApplyViewKey` y `ApplyMuteKey` directamente, y el unico llamador de la tabla es `DispatchFixedKey` (`:3267-3284`). El par rol a efecto sigue siendo una segunda tabla escrita a mano. | `refactor(teclas): una sola tabla con tecla, rol y efecto` |
| 4 | `deuda` | `Main.cs:3188-3222`, `:3144-3145`; `KeyBindings.cs:159-164`, `:190-200` | **El guardian no ve dos constantes con la misma tecla.** `FixedRoleFor` se queda con la primera (`:3190-3196`), `HasFixedDispatch` responde por rol y no por tecla (`:3225-3226`) y `Reserved` colapsa el duplicado en el `HashSet`: las dos constantes pasan `despacho=` y la franja exige que la tecla aparezca, asi que el segundo rol queda muerto en silencio -el modo de falla que el 506 dijo cerrar-. Lo mismo si `Fixed.All` quedara vacio: toda comprobacion pasa y las seis teclas quedan libres para el mapa. El desempate esta declarado pero nada lo prohibe. | `test(teclas): las fijas son distintas y la lista no puede quedar vacia` |
| 5 | `deuda` | `FleetSave.cs:384`; `FleetSaveTests.cs:297`; `TODO.md:630` | **El 498 sigue sin hacerse:** el literal es `const`, se incrusta en `Ors.Game` y en la prueba, y `LegacyFleetJson` copia el mismo `const`, de modo que una edicion mueve el testigo y la escena a la vez. Ya documentado (`REVISION-501.md:27`); el item sigue abierto. | item 498 |
| 6 | `deuda` | `VesselDesign.cs:20-23` frente a `VesselDesignStore.cs:18-29`, `:68` | **Dos criterios para lo que sube la version.** El color no la sube y las cifras si, pero un lector anterior descarta `CustomColor` igual que descarta `Isp` y `DryMass` y reescribe el plano sin el; el argumento de que el color si fue aditivo de verdad no se distingue en el archivo. | `docs(guardado): una sola regla para lo que sube la version` |
| 7 | `deuda` | `SaveVersionTests.cs:128-153`, `:136` | **La prueba que dice medir la partida de la version nueva arma una v3.** Abre por el rango, pero el archivo que el escritor produce hoy (v4 con las cifras) no lo mide esta prueba, y el comentario de la clase (`:16-18`) ya declara la 4. | `test(guardado): la partida de la version nueva usa CurrentVersion` |
| 8 | `deuda` | `Main.cs:438-439`; `analisis/cambios/499-applysettings-medido.md:56-63` | **El 499 midio la puerta estatica, pero no la linea que convierte campos en argumentos:** mutar `_world` por `WorldSettings.Default` ahi sigue en verde, y el fragmento lo declara. Es un hueco de la escena, no del codigo. | medicion del arranque completo (C08/C12) |
| 9 | `deuda` | `TODO.md:638`; falta `analisis/PRUEBAS-DIENTES-VERSION-PIEZA.md` | **El 502 creo `VersionDatosPorPiezaTests` (6) sin fila de auditoria:** `cobertura-mutacion` queda en 123 de 124. Es el mismo hueco que el 500 cerro para la escala. | item 508 |
| 10 | `correcto` | `SaveGame.cs:456`, `:462`, `:929`; `FleetSave.cs:292-299`, `:352-358`; `VesselDesignStore.cs:90` | Ningun lector de las dos versiones subidas compara por igualdad; el piso no sube y una v3 sigue abriendo (`VersionDatosPorPiezaTests.cs:93-126`), mientras el lector v3 modelado rechaza la v4 (`:77-90`). Las seis pruebas que fijan la clave `Version` en 4 quedaron al dia. | - |
| 11 | `correcto` | `SelfTest.Fleet.cs:448-452` | El caso 5c ya no parchea un literal que el escritor dejo de emitir: sube la version desde `SaveGameService.CurrentVersion`, asi que el rechazo se ejerce tambien con la 4. | - |
| 12 | `correcto` | `FleetSave.cs:30-70`, `:185-196`; `PersistenceGuardTests.cs:222-237`, `:262-274` | El sobre no tiene version propia y el numero de la raiz se ignora; el contenido se valida por nave. Un sobre con naves v4 abre (rango) y una compilacion v3 lo rechaza por la nave. | - |
| 13 | `correcto` | `KeyMap.cs:38`, `:48`, `:54`, `:63-67`, `:96`, `:108`, `:117`, `:126`; `SettingsPanel.cs:644-652` | El aviso del 503 tiene un dueno -la ultima carga- y una sola puerta de retiro por la que pasan reasignar, volver a fabrica y guardar; un rechazo no la toca. La escena mide los dos extremos (`SelfTest.Screens.cs:802-867`). | - |
| 14 | `correcto` | `Main.cs:1081`, `:3164-3172`, `:3267-3284`; `SelfTest.Hud.cs:609-619` | El despacho de las fijas se recorre y la franja se contrasta contra `Fixed.All`, no contra una copia: una septima constante deja roja la escena en `fijas=` antes de quedar muda. | - |
| 15 | `correcto` | `SelfTest.Screens.cs:1685` frente a `Main.cs:438-439`, `:91` | La escena entra por la misma puerta estatica que el juego y con el `Warp` de la flota, que es lo que resuelve la sobrecarga. | - |
| 16 | `correcto` | `ScaledNumbers.cs:84-97`; `SaveGame.cs:978-983`; `VesselDesignStore.cs:130-134` | La guarda de finitud rechaza negativos y no finitos en un solo dueno y cada lector la convierte a su excepcion; el desbordamiento y los literales se prueban por separado (`EscalaPersistidaTests.cs:291-330`, `:332-369`). No se ejecuto: ver Limites. | - |
| 17 | `correcto` | `KeyBindings.cs:159-164`, `:191`; `Main.cs:3234-3237`; `SelfTest.Hud.cs:613`; `Hud.cs:304-337` | `Fixed.All` no es dato sin lector: alimenta `Reserved`, la tabla de roles y la prueba, y la franja sigue nombrando las seis constantes. | - |
| 18 | `correcto` | `KeyMap.cs:126`; `KeyBindings.cs:262-263`, `:469` | `Moved` se llena en la carga, se lee en Ajustes y se retira con el mapa; no queda dato escrito sin lector. | - |
| 19 | `correcto` | `WorldSettings.cs:78`; `SaveGame.cs:805-824`; `SolarSystemLoader.cs:427` | `DifficultyScalesBodies` sigue sin lector y no viaja en el sobre - ya documentado (`REVISION-501.md:26`); el 502 no lo toco. | - |
| 20 | `correcto` | `ScaledNumbers.cs:41-46` | Las dos cifras se escriben juntas cuando difiere una - ya documentado (`REVISION-501.md:25`), sin cambios. | - |

## Veredicto por item

| item | veredicto |
|---|---|
| 498 | **no implementado** (#5) |
| 499 | cumplido con deuda declarada (#8) |
| 500 | cumplido con deuda (#2): las filas existen, pero el 502 y el 507 las dejaron sin linea |
| 502 | cumplido; deudas #6, #7 y #9, y la reserva de #1 a su justificacion |
| 503 | cumplido |
| 506 | cumplido con deuda (#3, #4) |
| 507 | cumplido; su afirmacion sobre `1e400` no se ejecuto |

## Ya documentado, no reabierto

- `ScaledNumbers.Of` escribe las dos cifras cuando difiere una: `REVISION-501.md:25`.
- `DifficultyScalesBodies` sin lector y fuera del sobre: `REVISION-501.md:26`; sigue igual.
- El 498 (`const` y pin por hash): `REVISION-501.md:27` y `TODO.md:630`; sigue abierto.
- Origen del 498 y del despacho fijo: `REVISION-488.md` #10 y `REVISION-479.md` #3.
- El comentario de `Scaled` que decia que la copia no viajaba: **cerrado**, `Editor.cs:2307-2310` ya dice que viaja (501 #7).
- El defecto de version del 501 (#1) y el mensaje inalcanzable (#8): **cerrados** por 502 y 507.
- La septima tecla sin despacho (#6): **cerrada** por 506, salvo los dos huecos del guardian (#3, #4).

## Limites

- Sin `dotnet`, sin Godot y sin `git`: no hay rojo ni verde observado; el hallazgo de #1 y la
  alcanzabilidad de #16 salen de leer lector y escritor, no de ejecutar.
- La afirmacion del 507 de que `1e400` desborda a infinito no se ejecuto. El comando que la
  fija es `dotnet test --filter "FullyQualifiedName~EscalaPersistidaTests"`.
- La perdida de combustible de #1 se demuestra con
  `dotnet test --filter "FullyQualifiedName~FleetCompatibilityTests"` sobre un archivo que
  escriba el escalar `Fuel`, que hoy la prueba no escribe.
- No se creo ni modifico ningun otro archivo.

## Key Learnings

- Subir la version no alcanza si otra puerta de carga reescribe el contenido: la compatibilidad se mide por camino, no por numero, y un piso que se queda en 1 promete una perdida cero que la puerta de flota no cumple.
- Un guardian que exige "hay una entrada por rol" no prueba que la entrada haga lo suyo: mientras el par rol a efecto viva en una segunda tabla, la prueba sigue apuntando al lado equivocado del cable.
- Las filas de mutacion son parte de lo que vigilan: cualquier insercion arriba de la linea citada convierte la auditoria en una cita muerta, y nadie la relee hasta que se usa para decidir.
