# Pruebas dientes de la gravedad de contacto

Ítem 600. `GravedadDeContactoTests` (3 casos) nació en el ítem 593 (C17-c, P1 A2 de
`C13-REVISION.md`) y quedó sin fila de auditoría: la cifra estaba en **148 / 149**
y era la única suite sin auditar. Con este informe entra al índice y la cifra pasa
a **149 / 149**, con **0** suites sin auditar.

La superficie de esta unidad fue de **mutación y reversión** en
`src/Ors.Core/Physics/` y `game/Scripts/`. La suite conserva **3 casos** y la
suite completa sigue en **1152**. Se agregaron **tres aserciones** en dos casos
(filas 3, 4 y 7 de la tabla), porque las mutaciones correspondientes quedaron
verdes en la primera pasada.

Método por fila: (1) una edición en `src/` o en `game/Scripts/`; (2) para `src/`,
`dotnet build <repo>-worktrees\ors-dientes-gravedad\tests\Ors.Core.Tests\Ors.Core.Tests.csproj
-t:Rebuild` (ruta **absoluta**) y `dotnet test <csproj> --no-build --filter
"FullyQualifiedName~GravedadDeContactoTests"`; para `game/` no hace falta
compilar, porque la guarda lee el archivo en tiempo de corrida; (3) restauración
escribiendo de vuelta el texto original y comparación de SHA-256 del archivo;
(4) `-t:Rebuild` después de cada restauración de `src/`. **8 mutaciones distintas,
11 corridas de la suite y 3 restauraciones verificadas por SHA-256.**

No se lanzó Godot. `Get-Process Godot*` no devolvió ningún proceso antes de la
primera mutación ni al cerrar; toda la evidencia sale de `dotnet test`.

## Inventario de ramas

`lineas` es el rango del método en el archivo de prueba final y `rama` es el
código que ese método mira.

| grupo | metodo | lineas (archivo:linea) | rama vigilada |
|---|---|---|---|
| GravedadDeContactoTests | `ElJuego_NoLeeLaGravedadDelCuerpoPorSuCuenta` | `GravedadDeContactoTests.cs:31-59` | la guarda de fuente: `:43-46` descarta los `SelfTest*` y `:51` busca `.GravityAt(` en el resto de `game/Scripts`. Los dos consumidores productivos son `Hud.Telemetry.cs:349` y `Hud.Marks.cs:256` |
| GravedadDeContactoTests | `ElHud_ConsultaLaMismaPuertaQueElPasoDeRodadura` | `GravedadDeContactoTests.cs:61-81` | el texto de los mismos dos archivos: `:72-73` la cadena suelta y `:79-80` la llamada `Sim.ContactGravityMagnitudeAt(` |
| GravedadDeContactoTests | `LaCargaPorRueda_SaleDeLaGravedadDeContacto` | `GravedadDeContactoTests.cs:92-138` | `FlightSimulator.cs:438-439` la puerta `ContactGravityMagnitudeAt`; `:1057` la lectura del paso de rodadura; `:1060` el número convertido en carga por rueda; `:130-137` la excepción de `NoGravity` |

## Tabla

`rama` es la rama mutada; `corrida` cita la línea de la aserción que falló, con el
archivo de prueba final. Las citas de `rojo observado` van separadas por `/` y
recortadas con `···` donde la salida repite la misma entrada.

| # | suite | prueba | rama | mutación | corrida | rojo observado | veredicto |
|---|---|---|---|---|---|---|---|
| 1 | GravedadDeContactoTests | GravedadDeContactoTests.ElJuego_NoLeeLaGravedadDelCuerpoPorSuCuenta | `Hud.Telemetry.cs:349` la lectura del HUD | `double gravity = Sim.ContactGravityMagnitudeAt(Sim.RigidBody.Position);` → `double gravity = Sim.CurrentBody.GravityAt(Sim.RigidBody.Position).Magnitude;` | FALLO en `GravedadDeContactoTests.cs:55` | `la capa de juego tiene que consultar la gravedad por el simulador y no por el cuerpo: Hud.Telemetry.cs` / `Con error! - Con error: 1, Superado: 2, Omitido: 0, Total: 3` | muerde |
| 2 | GravedadDeContactoTests | GravedadDeContactoTests.ElJuego_NoLeeLaGravedadDelCuerpoPorSuCuenta | `Hud.Marks.cs:256` la otra lectura del HUD | `double gravity = Sim.ContactGravityMagnitudeAt(Sim.RigidBody.Position);` → `double gravity = Sim.CurrentBody.GravityAt(Sim.RigidBody.Position).Magnitude;` | FALLO en `GravedadDeContactoTests.cs:55` | `la capa de juego tiene que consultar la gravedad por el simulador y no por el cuerpo: Hud.Marks.cs` / `Con error! - Con error: 1, Superado: 2, Omitido: 0, Total: 3` | muerde |
| 3 | GravedadDeContactoTests | GravedadDeContactoTests.ElHud_ConsultaLaMismaPuertaQueElPasoDeRodadura | `Hud.Telemetry.cs:349` la puerta consultada por la telemetría | `double gravity = Sim.ContactGravityMagnitudeAt(Sim.RigidBody.Position);` → `double gravity = Sim.CurrentBody.SurfaceGravity;` | FALLO en `GravedadDeContactoTests.cs:79` (aserción agregada) | `Assert.Contains Failure: Sub-string not found` / `Not found: "Sim.ContactGravityMagnitudeAt("` / `Con error! - Con error: 1, Superado: 2, Omitido: 0, Total: 3` | muerde (nació verde: cerró con aserción) |
| 4 | GravedadDeContactoTests | GravedadDeContactoTests.ElHud_ConsultaLaMismaPuertaQueElPasoDeRodadura | `Hud.Marks.cs:256` la puerta consultada por las marcas | `double gravity = Sim.ContactGravityMagnitudeAt(Sim.RigidBody.Position);` → `double gravity = Sim.CurrentBody.SurfaceGravity;` | FALLO en `GravedadDeContactoTests.cs:80` (aserción agregada) | `Assert.Contains Failure: Sub-string not found` / `Not found: "Sim.ContactGravityMagnitudeAt("` / `Con error! - Con error: 1, Superado: 2, Omitido: 0, Total: 3` | muerde (nació verde: cerró con aserción) |
| 5 | GravedadDeContactoTests | GravedadDeContactoTests.LaCargaPorRueda_SaleDeLaGravedadDeContacto | `FlightSimulator.cs:439` la puerta del contacto | `=> CurrentBody.GravityAt(position).Magnitude;` → `=> MathUtil.G0;` | FALLO en `GravedadDeContactoTests.cs:111` | `Assert.Equal Failure: Values are not within 12 decimal places` / `Expected: 1,6157690737720001 (rounded from 1,6157690737715729)` / `Actual: 9,8000000000000007 (rounded from 9,8000000000000007)` | muerde |
| 6 | GravedadDeContactoTests | GravedadDeContactoTests.LaCargaPorRueda_SaleDeLaGravedadDeContacto | `FlightSimulator.cs:439` la gravedad del punto | `=> CurrentBody.GravityAt(position).Magnitude;` → `=> CurrentBody.SurfaceGravity;` | FALLO en `GravedadDeContactoTests.cs:111` | `Assert.Equal Failure: Values are not within 12 decimal places` / `Expected: 1,6157690737720001 (rounded from 1,6157690737715729)` / `Actual: 1,6200000000000001 (rounded from 1,6200000000000001)` | muerde |
| 7 | GravedadDeContactoTests | GravedadDeContactoTests.LaCargaPorRueda_SaleDeLaGravedadDeContacto | `FlightSimulator.cs:439` la puerta no aplica `NoGravity` | `=> CurrentBody.GravityAt(position).Magnitude;` → `=> GravityAt(position).Magnitude;` (la puerta que filtra `NoGravity`) | FALLO en `GravedadDeContactoTests.cs:134` (aserción agregada) | `Assert.Equal Failure: Values are not within 12 decimal places` / `Expected: 1,615768900225 (rounded from 1,6157689002250184)` / `Actual: 0 (rounded from 0)` | muerde (nació verde: cerró con aserción) |
| 8 | GravedadDeContactoTests | GravedadDeContactoTests.LaCargaPorRueda_SaleDeLaGravedadDeContacto | `FlightSimulator.cs:1057` la lectura del paso de rodadura | `double gravityMagnitude = ContactGravityMagnitudeAt(_rigidBody.Position);` → `double gravityMagnitude = MathUtil.G0;` | FALLO en `GravedadDeContactoTests.cs:126` | `la rueda tiene que cobrar la carga de la gravedad de contacto: esperaba 1,615769073771573 m/s y hay 9,737667213191465 m/s` / `Con error! - Con error: 1, Superado: 2, Omitido: 0, Total: 3` | muerde |

## Las aserciones que cerraron huecos

Tres ramas dejaron la suite en verde en la primera pasada. Las tres se cerraron con
aserción y se volvieron a mutar hasta el rojo. No se agregó ningún caso.

| # | rama | aserción agregada | por qué no caía |
|---|---|---|---|
| 3 y 4 | `Hud.Telemetry.cs:349` y `Hud.Marks.cs:256` la puerta consultada | `GravedadDeContactoTests.cs:79-80`, `Assert.Contains("Sim.ContactGravityMagnitudeAt(",...)` | `:72-73` buscaban la cadena suelta y el propio comentario de los dos archivos la nombra (`Hud.Telemetry.cs:339`, `Hud.Marks.cs:240`): una lectura distinta del cuerpo dejaba la prueba verde. Verde observado antes de la aserción: `Correctas! - Con error: 0, Superado: 3, Omitido: 0, Total: 3` |
| 7 | `FlightSimulator.cs:439` la excepción de `NoGravity` | `GravedadDeContactoTests.cs:130-137`: enciende `SandboxOptions(NoGravity: true)` y afirma que la puerta sigue devolviendo la gravedad del cuerpo en ese punto, a 12 decimales | ninguna prueba del archivo encendía la casilla: con la puerta filtrada el vector sigue valiendo lo mismo en el fixture, que no tiene sandbox. Verde observado antes de la aserción: `Correctas! - Con error: 0, Superado: 3, Omitido: 0, Total: 3` |

## Ramas que esta unidad no mutó

| # | rama o archivo | mutación que la voltearía | qué se observó | por qué no se aplicó |
|---|---|---|---|---|
| N1 | `FlightSimulator.cs:1079-1081` la cuesta del paso de rodadura | `gravityMagnitude` → `MathUtil.G0` en el argumento de `TractionRules.SlopeAcceleration` | **verde** en esta suite (`Correctas! - Con error: 0, Superado: 3`); rojo en `TractionTests.EnUnaPendiente_LaGravedadEmpujaHaciaAbajo` (`TractionTests.cs:513`, `Expected: 0,47057539999999998 ··· Actual: 0,470528`) y en `TractionTests.EnUnaPendiente_LaRuedaNecesitaMasTraccionParaSubir` (`Expected: -0,079681045000000006 ··· Actual: -0,084925840000000002`) | el fixture de esta suite tiene una pendiente que resta menos de 0,02 m/s en un segundo: la diferencia no llega a la tolerancia de 0,1. La rama ya la vigila `TractionTests`, con dos casos y rojo literal |
| N2 | `GravedadDeContactoTests.cs:43-46` la exclusión de los `SelfTest*` | quitar el `Where` del filtro | la línea base corre verde **mientras** cuatro archivos `SelfTest*` contienen `.GravityAt(` (`SelfTest.Flight.cs:665`, `:683`; `SelfTest.Hud.cs:1100`, `:4725`) | no se aplicó: sería una edición de la prueba, no de la fuente. Que la línea base esté verde con esas cuatro lecturas es la prueba de que la exclusión se ejerce en cada corrida |

## Lo que estas pruebas no cubren

- **El argumento que el HUD le pasa a la puerta.** `:79-80` fijan la llamada
  `Sim.ContactGravityMagnitudeAt(`, no el punto que recibe. Un HUD que pase
  `Vec2d.Zero` deja las tres pruebas verdes.
- **El número que el HUD publica.** `Ors.Core.Tests` no compila `game/`
  (`Ors.Core.Tests.csproj:18`): la suite fija que la capa de juego consulte la
  puerta, no que la formatee bien.
- **La pendiente del paso de rodadura** (N1): la vigila `TractionTests`, no esta
  suite.

## Evidencia literal

Línea base antes de tocar nada:

`text
dotnet test <repo>-worktrees\ors-dientes-gravedad\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~GravedadDeContactoTests"   (antes)
  Correctas! - Con error:     0, Superado:     3, Omitido:     0, Total:     3, Duración: 115 ms - Ors.Core.Tests.dll (net8.0)
pwsh tools/cobertura-mutacion.ps1   (antes)
   suites con auditoria: 148 / 149
   suites sin auditoria: 1
   pruebas auditadas: 449 de 1152 (39,0 %)
== Huecos abiertos (0)
== Suites sin auditoria (1), orden alfabetico
     1. GravedadDeContactoTests (3)
`

Archivos mutados y restaurados, con su SHA-256 de línea base:

`text
src\Ors.Core\Physics\FlightSimulator.cs   013349592056F94E1D99C1E310174C0060F9889AC4207B8F5D109DA5E02C6420
game\Scripts\Hud.Telemetry.cs             6E0C480BB9B0D2DF597E4BDAFCDBD4414B4508BCA9473A3B9A687B9BAC79679D
game\Scripts\Hud.Marks.cs                 BA0949EBE4421308055F57DDCF3D5FCA8A6F046F87027F847EBA3CA8F4B9DDAA
tests\Ors.Core.Tests\GravedadDeContactoTests.cs (al cerrar, con las tres aserciones)
`

Restauraciones verificadas: el hash de `FlightSimulator.cs` después de la última
mutación es el de la línea base (`0133495···`), y los agregados de `src/` y de
`game/` al cerrar son los del inicio, abajo.

## `src/` y `game/` idénticos

`text
src,  109 archivos.cs, SHA-256 agregado antes de la primera mutación: 20BEAC01A7DA307F531E2B3E23A81F77052154EAE6C8ACD301B468B47C05BFB6
src,  109 archivos.cs, SHA-256 agregado al cerrar:                    20BEAC01A7DA307F531E2B3E23A81F77052154EAE6C8ACD301B468B47C05BFB6
game,  37 archivos.cs, SHA-256 agregado antes de la primera mutación: C76FCEDD7A59BDE93ADD28B15B58B59CEB99B82C36A2E24CE28410C9AF170A1F
game,  37 archivos.cs, SHA-256 agregado al cerrar:                    C76FCEDD7A59BDE93ADD28B15B58B59CEB99B82C36A2E24CE28410C9AF170A1F
`

El agregado es el SHA-256 de la concatenación, en orden de ruta, de los SHA-256
en hexadecimal de cada `.cs` de la carpeta (sin `bin/`, `obj/` ni `.godot/`).

## Cierre

`text
dotnet test <repo>-worktrees\ors-dientes-gravedad\tests\Ors.Core.Tests\Ors.Core.Tests.csproj   (al cerrar)
  Correctas! - Con error:     0, Superado:  1152, Omitido:     0, Total:  1152, Duración: 2 s - Ors.Core.Tests.dll (net8.0)
`

`text
pwsh tools/cobertura-mutacion.ps1   (al cerrar)
== Informes leidos: 65
   tablas de auditoria: 70
   tablas ignoradas (no son de auditoria): 57
   suites con auditoria: 149 / 149
   suites sin auditoria: 0
   pruebas auditadas: 452 de 1152 (39,2 %)
   veredictos (filas): muerde 734 | diente corto 8 | no muerde 23 | sin clasificar 10
   coincide con las filas de veredicto flojo de la tabla: SI (41 esperadas)
   cubre las claves que la tabla marca flojas: SI (34 claves)
   filas de hueco: 41  ->  abiertas 0 | cerradas despues 41
   abiertas por veredicto: diente corto 0 | no muerde 0 | sin clasificar 0
== Huecos abiertos (0)
   452 auditadas + 700 en suites auditadas sin auditar + 0 en suites sin auditar = 1152   [OK]
== Suites sin auditoria (0), orden alfabetico
`

La suma de control cierra: **452 auditadas + 700 en suites auditadas sin auditar
+ 0 en suites sin auditar = 1152**, que es la fila de `--list-tests`. Las **13
filas no resueltas** y las **36 filas sin prueba concreta** son las mismas de
antes (`PRUEBAS-DIENTES-ANILLO.md:44`, `PRUEBAS-DIENTES-SANDBOX.md:172`); este
informe no aporta ninguna. Las tres tablas que no son de auditoría (inventario,
aserciones y ramas no mutadas) quedan en `tablas ignoradas`: 57 en total, tres
más que las 54 de antes.

## Key Learnings

- Una guarda de texto se satisface con el comentario: `Assert.Contains` de la
  cadena suelta quedaba verde con el HUD leyendo otra fuente, porque el propio
  comentario del archivo nombra la puerta. La aserción que muerde busca la
  llamada con el prefijo del simulador.
- La excepción de `NoGravity` en la puerta del contacto (`FlightSimulator.cs:432-436`)
  no la fijaba nadie: sin la casilla encendida en un fixture, filtrarla o no da
  el mismo número. Una aserción con `SandboxOptions(NoGravity: true)` la cierra.
- La segunda mitad de un cálculo compartido no hereda la cobertura de la primera:
  mutar la lectura del paso de rodadura (`:1057`) tumba esta suite, pero mutar el
  uso del mismo número en la cuesta (`:1081`) no, porque la pendiente del fixture
  queda por debajo de la tolerancia. Esa rama la vigila `TractionTests`.

